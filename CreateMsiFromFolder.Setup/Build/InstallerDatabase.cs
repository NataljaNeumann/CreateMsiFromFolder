/*
Copyright(c) 2026 NataljaNeumann@gmx.de

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files(the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and /or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions :

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT.IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
*/

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

//***********************************************************************************************************
/// <summary>
/// Wraps a native Windows Installer database handle used to prepare, inspect, 
/// and validate localized MSI packages.
/// </summary>
/// <remarks>
/// Writable instances use a transaction. Call Commit to persist changes and Dispose 
/// to release the native handle.
/// </remarks>
//***********************************************************************************************************
public sealed class InstallerDatabase : IDisposable
{
    //=======================================================================================================
    /// <summary>
    /// Native database handle owned by this instance. Zero indicates that the handle has been released.
    /// </summary>
    private uint m_hDatabase;

    //=======================================================================================================
    /// <summary>
    /// Opens an MSI database in read-only or transactional mode.
    /// </summary>
    /// <param name="strPath">Path to the MSI database.</param>
    /// <param name="bWritable">True to open the database for transactional edits.</param>
    //=======================================================================================================
    public InstallerDatabase(
        string strPath, 
        bool bWritable
        )
    {
        // MSI encodes read-only and transactional open modes as pointer-sized constants.
        Check(MsiOpenDatabase(strPath, (IntPtr)(bWritable ? 1 : 0), out m_hDatabase), "open " + strPath);
    }

    //=======================================================================================================
    /// <summary>
    /// Executes a query and reads the first field of its first result row.
    /// </summary>
    /// <param name="strSql">Windows Installer SQL query expected to return a row.</param>
    /// <returns>The first field as a string.</returns>
    //=======================================================================================================
    public string Query(
        string strSql
        )
    {
        uint hView;
        Check(MsiDatabaseOpenView(m_hDatabase, strSql, out hView), strSql);
        try
        {
            Check(MsiViewExecute(hView, 0), strSql);

            // Fetch one row only. An empty result is reported through Check like other API failures.
            uint hRecord;
            Check(MsiViewFetch(hView, out hRecord), strSql);
            try
            {
                // MSI record fields are one-based. Field 1 holds the first selected column.
                var oValue = new System.Text.StringBuilder(256);
                uint uLength = (uint)oValue.Capacity;
                Check(MsiRecordGetString(hRecord, 1, oValue, ref uLength), strSql);
                return oValue.ToString();
            }
            finally
            {
                // Release the row before the enclosing finally block releases the view.
                MsiCloseHandle(hRecord);
            }
        }
        finally
        {
            MsiCloseHandle(hView);
        }
    }

    //=======================================================================================================
    /// <summary>
    /// Executes a SQL statement without parameter values.
    /// </summary>
    /// <param name="strSql">Windows Installer SQL statement to execute.</param>
    //=======================================================================================================
    public void Execute(
        string strSql
        )
    {
        // A zero record handle signals that there are no SQL parameter values.
        Execute(strSql, 0);
    }


    //=======================================================================================================
    /// <summary>
    /// Scales the installer fonts and layout, and applies right-to-left attributes where requested.
    /// </summary>
    /// <param name="dblFontScale">Multiplier for font sizes. Dialog and control dimensions follow the actual rounded font scale.</param>
    /// <param name="bRightToLeft">True to adjust the reading order, alignment, and scrollbar placement of applicable controls.</param>
    /// <param name="strFaceName">Replacement font family, or null to keep the authored fonts.</param>
    //=======================================================================================================
    public void ScaleInterface(
        double dblFontScale, 
        bool bRightToLeft, 
        string strFaceName = null
        )
    {
        // These flags correspond to the MSI Control table's reading-order, alignment, and scrollbar bits.
        const int c_nRightToLeftReadingOrder = 0x20;
        const int c_nRightAligned = 0x40;
        const int c_nLeftScroll = 0x80;
        double dblLayoutScale = dblFontScale;

        // Scale the font records first so the final layout factor accounts for font-size rounding.
        ModifyRows("SELECT `TextStyle`, `Size`, `FaceName` FROM `TextStyle`", hRecord =>
        {
            int nOriginalSize = MsiRecordGetInteger(hRecord, 2);
            int nSize = Scale(nOriginalSize, dblFontScale);

            SetInteger(hRecord, 2, nSize);

            // A null override preserves each style's original font family.
            if (strFaceName != null)
            {
                Check(MsiRecordSetString(hRecord, 3, strFaceName), "set UI font family");
            }

            // A rounded font size can grow by more than the requested factor. Allow for the largest resulting ratio.
            dblLayoutScale = Math.Max(dblLayoutScale, (double)nSize / nOriginalSize);
        });

        // Apply the same layout factor to dialog frames and the controls they contain.
        ModifyRows("SELECT `Dialog`, `Width`, `Height` FROM `Dialog`", hRecord =>
        {
            SetInteger(hRecord, 2, Scale(MsiRecordGetInteger(hRecord, 2), dblLayoutScale));
            SetInteger(hRecord, 3, Scale(MsiRecordGetInteger(hRecord, 3), dblLayoutScale));
        });

        // Capture authored banner dimensions before resizing controls. The dialog ID links each text control to its banner.
        var oBanners = new Dictionary<string, int[]>();
        if (bRightToLeft)
        {
            VisitRows("SELECT `Dialog_`, `Width`, `Height` FROM `Control` WHERE `Control` = 'BannerBitmap'", hRecord =>
            {
                // Store width and height in that order, in the original dialog units.
                oBanners[ReadString(hRecord, 1)] = new[] { MsiRecordGetInteger(hRecord, 2), MsiRecordGetInteger(hRecord, 3) };
            }, false);
        }

        // Update each control using its original bounds. Dialog placement and size share one scale factor.
        ModifyRows("SELECT `Dialog_`, `Control`, `Type`, `X`, `Y`, `Width`, `Height`, `Attributes` FROM `Control`", hRecord =>
        {
            int nDluX = MsiRecordGetInteger(hRecord, 4);
            int nDluY = MsiRecordGetInteger(hRecord, 5);
            int nDluRight = nDluX + MsiRecordGetInteger(hRecord, 6);
            int nDluBottom = nDluY + MsiRecordGetInteger(hRecord, 7);
            // Control type affects the layout only for right-to-left packages.
            string strType = bRightToLeft ? ReadString(hRecord, 3) : null;
            int[] anBannerSize;

            // Apply the banner rule only to text that starts within the banner's vertical area.
            if (strType == "Text" && oBanners.TryGetValue(ReadString(hRecord, 1), out anBannerSize) && nDluY < anBannerSize[1])
            {
                // WixUI's banner is full-width and its square logo is at the
                // right edge. Leave its height plus a margin clear of text.
                // Keep at least one dialog unit of text width after reserving the logo area.
                nDluRight = Math.Max(nDluX + 1, anBannerSize[0] - anBannerSize[1] - 8);
            }

            // Scale and round the edges before deriving width and height so controls that share an edge stay aligned.
            SetInteger(hRecord, 4, Scale(nDluX, dblLayoutScale));
            SetInteger(hRecord, 5, Scale(nDluY, dblLayoutScale));
            SetInteger(hRecord, 6, Scale(nDluRight, dblLayoutScale) - Scale(nDluX, dblLayoutScale));
            SetInteger(hRecord, 7, Scale(nDluBottom, dblLayoutScale) - Scale(nDluY, dblLayoutScale));

            if (bRightToLeft)
            {
                int nDirection = 0;

                // Choose supported direction flags by control type. Only the list-style controls below get left-side scrollbars.
                switch (strType)
                {
                    case "Text":
                    case "CheckBox":
                        nDirection = c_nRightToLeftReadingOrder | c_nRightAligned;
                        break;
                    case "DirectoryCombo":
                    case "DirectoryList":
                    case "SelectionTree":
                    case "VolumeCostList":
                        nDirection = c_nRightToLeftReadingOrder | c_nRightAligned | c_nLeftScroll;
                        break;
                }

                // Controls with no matching rule keep their original attribute bits.
                if (nDirection != 0)
                {
                    // Preserve authored flags such as visibility and enabled state when adding direction bits.
                    int nAttributes = MsiRecordGetInteger(hRecord, 8);
                    SetInteger(hRecord, 8, nAttributes | nDirection);
                }
            }
        });
    }

    //=======================================================================================================
    /// <summary>
    /// Scales an integer and rounds halfway values away from zero.
    /// </summary>
    /// <param name="nValue">Original integer value.</param>
    /// <param name="dblFactor">Multiplier applied before rounding.</param>
    /// <returns>The scaled and rounded integer.</returns>
    //=======================================================================================================
    private static int Scale(
        int nValue, 
        double dblFactor
        )
    {
        // MSI stores these sizes and positions as integers, so fractional results must be rounded.
        return (int)Math.Round(nValue * dblFactor, MidpointRounding.AwayFromZero);
    }

    //=======================================================================================================
    /// <summary>
    /// Writes an integer to a field in a native MSI record.
    /// </summary>
    /// <param name="hRecord">Handle to the record to modify.</param>
    /// <param name="uField">One-based index of the field.</param>
    /// <param name="nValue">Integer value to store.</param>
    //=======================================================================================================
    private static void SetInteger(
        uint hRecord, 
        uint uField, 
        int nValue
        )
    {
        // Include the field index in any native error to identify the failing column.
        Check(MsiRecordSetInteger(hRecord, uField, nValue), "set integer field " + uField);
    }

    //=======================================================================================================
    /// <summary>
    /// Reads a string field from a native MSI record.
    /// </summary>
    /// <param name="hRecord">Handle to the record to read.</param>
    /// <param name="uField">One-based index of the field.</param>
    /// <returns>The field value as a string.</returns>
    //=======================================================================================================
    private static string ReadString(
        uint hRecord, 
        uint uField
        )
    {
        // MSI receives the available buffer capacity and returns the length of the field text.
        var oValue = new System.Text.StringBuilder(256);
        uint uLength = (uint)oValue.Capacity;

        Check(MsiRecordGetString(hRecord, uField, oValue, ref uLength), "read string field " + uField);

        return oValue.ToString();
    }

    //=======================================================================================================
    /// <summary>
    /// Applies a callback to each selected row and writes the changed record back through the view.
    /// </summary>
    /// <param name="strSql">Windows Installer SQL query selecting the rows to update.</param>
    /// <param name="dUpdate">Callback receiving each record handle while it is open.</param>
    //=======================================================================================================
    private void ModifyRows(
        string strSql, 
        Action<uint> dUpdate
        )
    {
        // Use the shared iterator with write-back enabled to retain the same handle lifetime as read-only visits.
        VisitRows(strSql, dUpdate, true);
    }

    //=======================================================================================================
    /// <summary>
    /// Enumerates native records and releases each record and the view when finished.
    /// </summary>
    /// <param name="strSql">Windows Installer SQL query selecting the rows to visit.</param>
    /// <param name="dVisit">Callback receiving a record handle valid for the duration of the call.</param>
    /// <param name="bWrite">True to update the row through the view after the callback returns.</param>
    //=======================================================================================================
    private void VisitRows(string strSql, Action<uint> dVisit, bool bWrite)
    {
        // Treat MSI's end-of-results status as normal completion before checking for errors.
        const uint c_uNoMoreItems = 259;
        const int c_nUpdateRow = 2;
        uint hView;

        Check(MsiDatabaseOpenView(m_hDatabase, strSql, out hView), strSql);

        try
        {
            Check(MsiViewExecute(hView, 0), strSql);

            // Fetch advances the cursor. Each successful fetch gives this loop a separate record to close.
            for (;;)
            {
                uint hRecord;
                uint uResult = MsiViewFetch(hView, out hRecord);

                if (uResult == c_uNoMoreItems)
                {
                    break;
                }

                Check(uResult, strSql);
                try
                {
                    // The callback borrows the record. It remains valid through any write-back.
                    dVisit(hRecord);

                    // The callback changes the record buffer. Update mode writes those changes to the current row.
                    if (bWrite)
                    {
                        Check(MsiViewModify(hView, c_nUpdateRow, hRecord), strSql);
                    }
                }
                finally
                {
                    // Release the fetched row before advancing, even if the callback or write-back failed.
                    MsiCloseHandle(hRecord);
                }
            }
        }
        finally
        {
            MsiCloseHandle(hView);
        }
    }

    //=======================================================================================================
    /// <summary>
    /// Stores an MST inside the MSI as a named substorage.
    /// </summary>
    /// <param name="strName">Name to assign to the transform in the _Storages table.</param>
    /// <param name="strPath">Path to the transform file.</param>
    //=======================================================================================================
    public void Embed(
        string strName, 
        string strPath
        )
    {
        // The two record fields correspond to the storage name and the file-backed data stream.
        uint hRecord = MsiCreateRecord(2);
        try
        {
            Check(MsiRecordSetString(hRecord, 1, strName), "name transform " + strName);
            Check(MsiRecordSetStream(hRecord, 2, strPath), "read transform " + strPath);

            // Bind the name and stream from the record to the two SQL placeholders.
            Execute("INSERT INTO `_Storages` (`Name`, `Data`) VALUES (?, ?)", hRecord);
        }
        finally
        {
            MsiCloseHandle(hRecord);
        }
    }

    //=======================================================================================================
    /// <summary>
    /// Applies an MST to the open database transaction.
    /// </summary>
    /// <param name="strPath">Path to the transform file.</param>
    //=======================================================================================================
    public void Apply(
        string strPath
        )
    {
        // Allow a code-page change so transforms can use a different code page from the base MSI.
        Check(MsiDatabaseApplyTransform(m_hDatabase, strPath, 32), "apply " + strPath);
    }

    //=======================================================================================================
    /// <summary>
    /// Sets the language in the MSI Template Summary and preserves its platform component.
    /// </summary>
    /// <param name="nLanguage">Numeric Windows Installer language identifier to write.</param>
    //=======================================================================================================
    public void SetTemplateLanguage(
        int nLanguage
        )
    {
        // The Template Summary is a string property with a platform and language separated by a semicolon.
        const uint c_uTemplateProperty = 7;
        const uint c_uStringType = 30;
        uint hSummary;

        // Open the summary through the existing database handle and reserve one property update.
        Check(MsiGetSummaryInformation(m_hDatabase, null, 1, out hSummary), "open MSI summary information");

        try
        {
            var oTemplate = new System.Text.StringBuilder(256);
            uint uLength = (uint)oTemplate.Capacity;
            uint uType;
            int nInteger;

            // This property is read as text. The integer output and FILETIME buffer are unused here.
            Check(MsiSummaryInfoGetProperty(hSummary, c_uTemplateProperty, out uType, out nInteger, IntPtr.Zero, oTemplate, ref uLength), "read MSI template");

            // Keep the platform prefix verbatim and replace the language portion with the requested identifier.
            string strPlatform = oTemplate.ToString().Split(';')[0];
            Check(MsiSummaryInfoSetProperty(hSummary, c_uTemplateProperty, c_uStringType, 0, IntPtr.Zero, strPlatform + ";" + nLanguage), "set MSI template language");

            // Persist edits to the summary stream before releasing its separate handle.
            Check(MsiSummaryInfoPersist(hSummary), "save MSI summary information");
        }
        finally
        {
            MsiCloseHandle(hSummary);
        }
    }

    //=======================================================================================================
    /// <summary>
    /// Commits the database transaction to the MSI file.
    /// </summary>
    //=======================================================================================================
    public void Commit()
    {
        // Publish the transaction explicitly. Dispose only releases the database handle.
        Check(MsiDatabaseCommit(m_hDatabase), "commit MSI database");
    }

    //=======================================================================================================
    /// <summary>
    /// Executes a SQL statement with an optional native parameter record.
    /// </summary>
    /// <param name="strSql">Windows Installer SQL statement to execute.</param>
    /// <param name="hRecord">Handle containing values for SQL placeholders, or zero when absent. The caller owns the handle.</param>
    //=======================================================================================================
    private void Execute(
        string strSql, 
        uint hRecord
        )
    {
        uint hView;

        Check(MsiDatabaseOpenView(m_hDatabase, strSql, out hView), strSql);

        try
        {
            // The caller retains ownership of the optional parameter record.
            Check(MsiViewExecute(hView, hRecord), strSql);
        }
        finally
        {
            MsiCloseHandle(hView);
        }
    }

    //=======================================================================================================
    /// <summary>
    /// Converts a nonzero Windows Installer API result into a Win32 exception.
    /// </summary>
    /// <param name="uResult">Native status code, with zero indicating success.</param>
    /// <param name="strOperation">Description of the failed operation to include in the exception.</param>
    //=======================================================================================================
    private static void Check(uint uResult, string strOperation)
    {
        // Retain the native error code so callers can distinguish MSI failures.
        if (uResult != 0)
        {
            throw new System.ComponentModel.Win32Exception((int)uResult, strOperation + " failed (" + uResult + ").");
        }
    }

    //=======================================================================================================
    /// <summary>
    /// Closes the owned database handle. Pending transactional edits require an explicit Commit to persist.
    /// </summary>
    //=======================================================================================================
    public void Dispose()
    {
        if (m_hDatabase != 0)
        {
            MsiCloseHandle(m_hDatabase);
            
            // Clear the handle so a second Dispose call has nothing to close.
            m_hDatabase = 0;
        }
    }


    //=======================================================================================================
    /// <summary>
    /// Reads an integer from a record.
    /// </summary>
    /// <param name="hRecord">Record handle.</param>
    /// <param name="uField">One-based field index.</param>
    /// <returns>The field value or the native null-integer sentinel.</returns>
    //=======================================================================================================
    [DllImport("msi.dll")]
    private static extern int MsiRecordGetInteger(uint hRecord, uint uField);

    //=======================================================================================================
    /// <summary>
    /// Sets an integer field in a record.
    /// </summary>
    /// <param name="hRecord">Record handle.</param>
    /// <param name="uField">One-based field index.</param>
    /// <param name="nValue">Value to store.</param>
    /// <returns>Windows Installer status code.</returns>
    //=======================================================================================================
    [DllImport("msi.dll")]
    private static extern uint MsiRecordSetInteger(uint hRecord, uint uField, int nValue);

    //=======================================================================================================
    /// <summary>
    /// Updates the result set through an open view.
    /// </summary>
    /// <param name="hView">View handle.</param>
    /// <param name="nMode">MSI modification mode.</param>
    /// <param name="hRecord">Record containing the values to write.</param>
    /// <returns>Windows Installer status code.</returns>
    //=======================================================================================================
    [DllImport("msi.dll")]
    private static extern uint MsiViewModify(uint hView, int nMode, uint hRecord);

    //=======================================================================================================
    /// <summary>
    /// Opens a database and returns an owned handle.
    /// </summary>
    /// <param name="strPath">Path to the MSI file.</param>
    /// <param name="pMode">Native persistence mode represented as a pointer-sized value.</param>
    /// <param name="hDatabase">Receives the database handle on success.</param>
    /// <returns>Windows Installer status code.</returns>
    //=======================================================================================================
    [DllImport("msi.dll", CharSet = CharSet.Unicode)]
    private static extern uint MsiOpenDatabase(string strPath, IntPtr pMode, out uint hDatabase);

    //=======================================================================================================
    /// <summary>
    /// Prepares an SQL view for execution.
    /// </summary>
    /// <param name="hDatabase">Open database handle.</param>
    /// <param name="strSql">Windows Installer SQL statement.</param>
    /// <param name="hView">Receives the view handle on success.</param>
    /// <returns>Windows Installer status code.</returns>
    //=======================================================================================================
    [DllImport("msi.dll", CharSet = CharSet.Unicode)]
    private static extern uint MsiDatabaseOpenView(uint hDatabase, string strSql, out uint hView);

    //=======================================================================================================
    /// <summary>
    /// Executes a prepared view.
    /// </summary>
    /// <param name="hView">View handle.</param>
    /// <param name="hRecord">Parameter record handle, or zero for an unparameterized statement.</param>
    /// <returns>Windows Installer status code.</returns>
    //=======================================================================================================
    [DllImport("msi.dll")]
    private static extern uint MsiViewExecute(uint hView, uint hRecord);

    //=======================================================================================================
    /// <summary>
    /// Fetches the next result row from a view.
    /// </summary>
    /// <param name="hView">Executed view handle.</param>
    /// <param name="hRecord">Receives the result record handle on success.</param>
    /// <returns>Windows Installer status code, including the end-of-results code.</returns>
    //=======================================================================================================
    [DllImport("msi.dll")]
    private static extern uint MsiViewFetch(uint hView, out uint hRecord);

    //=======================================================================================================
    /// <summary>
    /// Copies a record field into a string buffer.
    /// </summary>
    /// <param name="hRecord">Record handle.</param>
    /// <param name="uField">One-based field index.</param>
    /// <param name="oBuffer">Buffer that receives the field text.</param>
    /// <param name="uLength">Buffer capacity in characters on input and text length on output.</param>
    /// <returns>Windows Installer status code.</returns>
    //=======================================================================================================
    [DllImport("msi.dll", CharSet = CharSet.Unicode)]
    private static extern uint MsiRecordGetString(uint hRecord, uint uField, System.Text.StringBuilder oBuffer, ref uint uLength);

    //=======================================================================================================
    /// <summary>
    /// Allocates a record with the requested number of fields.
    /// </summary>
    /// <param name="uFields">Number of data fields to allocate.</param>
    /// <returns>The record handle or zero on failure.</returns>
    //=======================================================================================================
    [DllImport("msi.dll")]
    private static extern uint MsiCreateRecord(uint uFields);

    //=======================================================================================================
    /// <summary>
    /// Sets a string field in a record.
    /// </summary>
    /// <param name="hRecord">Record handle.</param>
    /// <param name="uField">One-based field index.</param>
    /// <param name="strValue">Text to store.</param>
    /// <returns>Windows Installer status code.</returns>
    //=======================================================================================================
    [DllImport("msi.dll", CharSet = CharSet.Unicode)]
    private static extern uint MsiRecordSetString(uint hRecord, uint uField, string strValue);

    //=======================================================================================================
    /// <summary>
    /// Sets a record field to a stream backed by a file.
    /// </summary>
    /// <param name="hRecord">Record handle.</param>
    /// <param name="uField">One-based field index.</param>
    /// <param name="strPath">Path to the input file.</param>
    /// <returns>Windows Installer status code.</returns>
    //=======================================================================================================
    [DllImport("msi.dll", CharSet = CharSet.Unicode)]
    private static extern uint MsiRecordSetStream(uint hRecord, uint uField, string strPath);

    //=======================================================================================================
    /// <summary>
    /// Applies a transform to an open database.
    /// </summary>
    /// <param name="hDatabase">Writable database handle.</param>
    /// <param name="strPath">Path to the MST file.</param>
    /// <param name="nErrorConditions">MSI bitmask that controls which transform errors to suppress.</param>
    /// <returns>Windows Installer status code.</returns>
    //=======================================================================================================
    [DllImport("msi.dll", CharSet = CharSet.Unicode)]
    private static extern uint MsiDatabaseApplyTransform(uint hDatabase, string strPath, int nErrorConditions);

    //=======================================================================================================
    /// <summary>
    /// Opens an MSI summary-information stream.
    /// </summary>
    /// <param name="hDatabase">Open database handle, or zero when opening by path.</param>
    /// <param name="strPath">Database path when opening by filename. This wrapper passes null 
    /// with a database handle.</param>
    /// <param name="uUpdates">Maximum number of properties to update.</param>
    /// <param name="hSummary">Receives the summary-information handle on success.</param>
    /// <returns>Windows Installer status code.</returns>
    //=======================================================================================================
    [DllImport("msi.dll", CharSet = CharSet.Unicode)]
    private static extern uint MsiGetSummaryInformation(uint hDatabase, string strPath, uint uUpdates, out uint hSummary);
 
    //=======================================================================================================
    /// <summary>
    /// Reads a typed summary-information property.
    /// </summary>
    /// <param name="hSummary">Summary-information handle.</param>
    /// <param name="uProperty">Summary property identifier.</param>
    /// <param name="uType">Receives the native property type.</param>
    /// <param name="nInteger">Receives the integer value for an integer property.</param>
    /// <param name="pTime">Pointer to a FILETIME output buffer, or zero when unused.</param>
    /// <param name="oText">Buffer that receives the value of a string property.</param>
    /// <param name="uLength">String buffer capacity on input and text length on output.</param>
    /// <returns>Windows Installer status code.</returns>
     //=======================================================================================================
   [DllImport("msi.dll", CharSet = CharSet.Unicode)]
    private static extern uint MsiSummaryInfoGetProperty(uint hSummary, uint uProperty, out uint uType, 
        out int nInteger, IntPtr pTime, System.Text.StringBuilder oText, ref uint uLength);

    //=======================================================================================================
    /// <summary>
    /// Sets a typed summary-information property.
    /// </summary>
    /// <param name="hSummary">Summary-information handle.</param>
    /// <param name="uProperty">Summary property identifier.</param>
    /// <param name="uType">Native property type.</param>
    /// <param name="nInteger">Value for an integer property.</param>
    /// <param name="pTime">Pointer to a FILETIME value, or zero when unused.</param>
    /// <param name="strText">Value for a string property.</param>
    /// <returns>Windows Installer status code.</returns>
    //=======================================================================================================
    [DllImport("msi.dll", CharSet = CharSet.Unicode)]
    private static extern uint MsiSummaryInfoSetProperty(uint hSummary, uint uProperty, uint uType, 
        int nInteger, IntPtr pTime, string strText);

    //=======================================================================================================
    /// <summary>
    /// Writes changes to the summary-information stream.
    /// </summary>
    /// <param name="hSummary">Summary-information handle.</param>
    /// <returns>Windows Installer status code.</returns>
    //=======================================================================================================
    [DllImport("msi.dll")]
    private static extern uint MsiSummaryInfoPersist(uint hSummary);

    //=======================================================================================================
    /// <summary>
    /// Commits changes to a database.
    /// </summary>
    /// <param name="hDatabase">Writable database handle.</param>
    /// <returns>Windows Installer status code.</returns>
    //=======================================================================================================
    [DllImport("msi.dll")]
    private static extern uint MsiDatabaseCommit(uint hDatabase);

    //=======================================================================================================
    /// <summary>
    /// Releases a Windows Installer handle.
    /// </summary>
    /// <param name="hHandle">Native handle to close.</param>
    /// <returns>Windows Installer status code.</returns>
    //=======================================================================================================
    [DllImport("msi.dll")]
    private static extern uint MsiCloseHandle(uint hHandle);
    
}
