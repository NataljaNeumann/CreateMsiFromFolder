using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

public sealed class InstallerDatabase : IDisposable
{
    private uint handle;

    public InstallerDatabase(string path, bool writable)
    {
        Check(MsiOpenDatabase(path, (IntPtr)(writable ? 1 : 0), out handle), "open " + path);
    }

    public string Query(string sql)
    {
        uint view;
        Check(MsiDatabaseOpenView(handle, sql, out view), sql);
        try
        {
            Check(MsiViewExecute(view, 0), sql);
            uint record;
            Check(MsiViewFetch(view, out record), sql);
            try
            {
                var value = new System.Text.StringBuilder(256);
                uint length = (uint)value.Capacity;
                Check(MsiRecordGetString(record, 1, value, ref length), sql);
                return value.ToString();
            }
            finally
            {
                MsiCloseHandle(record);
            }
        }
        finally
        {
            MsiCloseHandle(view);
        }
    }

    public void Execute(string sql)
    {
        Execute(sql, 0);
    }


    public void ScaleInterface(double fontScale, bool rightToLeft, string faceName = null)
    {
        const int rightToLeftReadingOrder = 0x20;
        const int rightAligned = 0x40;
        const int leftScroll = 0x80;
        double layoutScale = fontScale;

        ModifyRows("SELECT `TextStyle`, `Size`, `FaceName` FROM `TextStyle`", record =>
        {
            int original = MsiRecordGetInteger(record, 2);
            int size = Scale(original, fontScale);
            SetInteger(record, 2, size);
            if (faceName != null)
            {
                Check(MsiRecordSetString(record, 3, faceName), "set UI font family");
            }
            layoutScale = Math.Max(layoutScale, (double)size / original);
        });

        ModifyRows("SELECT `Dialog`, `Width`, `Height` FROM `Dialog`", record =>
        {
            SetInteger(record, 2, Scale(MsiRecordGetInteger(record, 2), layoutScale));
            SetInteger(record, 3, Scale(MsiRecordGetInteger(record, 3), layoutScale));
        });

        var banners = new Dictionary<string, int[]>();
        if (rightToLeft)
        {
            VisitRows("SELECT `Dialog_`, `Width`, `Height` FROM `Control` WHERE `Control` = 'BannerBitmap'", record =>
            {
                banners[ReadString(record, 1)] = new[] { MsiRecordGetInteger(record, 2), MsiRecordGetInteger(record, 3) };
            }, false);
        }

        ModifyRows("SELECT `Dialog_`, `Control`, `Type`, `X`, `Y`, `Width`, `Height`, `Attributes` FROM `Control`", record =>
        {
            int x = MsiRecordGetInteger(record, 4);
            int y = MsiRecordGetInteger(record, 5);
            int right = x + MsiRecordGetInteger(record, 6);
            int bottom = y + MsiRecordGetInteger(record, 7);
            string type = rightToLeft ? ReadString(record, 3) : null;
            int[] banner;
            if (type == "Text" && banners.TryGetValue(ReadString(record, 1), out banner) && y < banner[1])
            {
                // WixUI's banner is full-width and its square logo is at the
                // right edge. Leave its height plus a margin clear of text.
                right = Math.Max(x + 1, banner[0] - banner[1] - 8);
            }

            SetInteger(record, 4, Scale(x, layoutScale));
            SetInteger(record, 5, Scale(y, layoutScale));
            SetInteger(record, 6, Scale(right, layoutScale) - Scale(x, layoutScale));
            SetInteger(record, 7, Scale(bottom, layoutScale) - Scale(y, layoutScale));

            if (rightToLeft)
            {
                int direction = 0;
                switch (type)
                {
                    case "Text":
                    case "CheckBox":
                        direction = rightToLeftReadingOrder | rightAligned;
                        break;
                    case "DirectoryCombo":
                    case "DirectoryList":
                    case "SelectionTree":
                    case "VolumeCostList":
                        direction = rightToLeftReadingOrder | rightAligned | leftScroll;
                        break;
                }

                if (direction != 0)
                {
                    int attributes = MsiRecordGetInteger(record, 8);
                    SetInteger(record, 8, attributes | direction);
                }
            }
        });
    }

    private static int Scale(int value, double factor)
    {
        return (int)Math.Round(value * factor, MidpointRounding.AwayFromZero);
    }

    private static void SetInteger(uint record, uint field, int value)
    {
        Check(MsiRecordSetInteger(record, field, value), "set integer field " + field);
    }

    private static string ReadString(uint record, uint field)
    {
        var value = new System.Text.StringBuilder(256);
        uint length = (uint)value.Capacity;
        Check(MsiRecordGetString(record, field, value, ref length), "read string field " + field);
        return value.ToString();
    }

    private void ModifyRows(string sql, Action<uint> update)
    {
        VisitRows(sql, update, true);
    }

    private void VisitRows(string sql, Action<uint> visit, bool write)
    {
        const uint noMoreItems = 259;
        const int updateRow = 2;

        uint view;
        Check(MsiDatabaseOpenView(handle, sql, out view), sql);
        try
        {
            Check(MsiViewExecute(view, 0), sql);
            for (;;)
            {
                uint record;
                uint result = MsiViewFetch(view, out record);
                if (result == noMoreItems)
                {
                    break;
                }

                Check(result, sql);
                try
                {
                    visit(record);
                    if (write)
                    {
                        Check(MsiViewModify(view, updateRow, record), sql);
                    }
                }
                finally
                {
                    MsiCloseHandle(record);
                }
            }
        }
        finally
        {
            MsiCloseHandle(view);
        }
    }

    public void Embed(string name, string path)
    {
        uint record = MsiCreateRecord(2);
        try
        {
            Check(MsiRecordSetString(record, 1, name), "name transform " + name);
            Check(MsiRecordSetStream(record, 2, path), "read transform " + path);
            Execute("INSERT INTO `_Storages` (`Name`, `Data`) VALUES (?, ?)", record);
        }
        finally
        {
            MsiCloseHandle(record);
        }
    }

    public void Apply(string path)
    {
        Check(MsiDatabaseApplyTransform(handle, path, 32), "apply " + path);
    }

    public void SetTemplateLanguage(int language)
    {
        const uint templateProperty = 7;
        const uint stringType = 30;
        uint summary;
        Check(MsiGetSummaryInformation(handle, null, 1, out summary), "open MSI summary information");
        try
        {
            var template = new System.Text.StringBuilder(256);
            uint length = (uint)template.Capacity;
            uint type;
            int integer;
            Check(MsiSummaryInfoGetProperty(summary, templateProperty, out type, out integer, IntPtr.Zero, template, ref length), "read MSI template");
            string platform = template.ToString().Split(';')[0];
            Check(MsiSummaryInfoSetProperty(summary, templateProperty, stringType, 0, IntPtr.Zero, platform + ";" + language), "set MSI template language");
            Check(MsiSummaryInfoPersist(summary), "save MSI summary information");
        }
        finally
        {
            MsiCloseHandle(summary);
        }
    }

    public void Commit()
    {
        Check(MsiDatabaseCommit(handle), "commit MSI database");
    }

    private void Execute(string sql, uint record)
    {
        uint view;
        Check(MsiDatabaseOpenView(handle, sql, out view), sql);
        try
        {
            Check(MsiViewExecute(view, record), sql);
        }
        finally
        {
            MsiCloseHandle(view);
        }
    }

    private static void Check(uint result, string operation)
    {
        if (result != 0)
        {
            throw new System.ComponentModel.Win32Exception((int)result, operation + " failed (" + result + ").");
        }
    }

    public void Dispose()
    {
        if (handle != 0)
        {
            MsiCloseHandle(handle);
            handle = 0;
        }
    }


    [DllImport("msi.dll")]
    private static extern int MsiRecordGetInteger(uint record, uint field);
    [DllImport("msi.dll")]
    private static extern uint MsiRecordSetInteger(uint record, uint field, int value);
    [DllImport("msi.dll")]
    private static extern uint MsiViewModify(uint view, int mode, uint record);
    [DllImport("msi.dll", CharSet = CharSet.Unicode)]
    private static extern uint MsiOpenDatabase(string path, IntPtr mode, out uint database);
    [DllImport("msi.dll", CharSet = CharSet.Unicode)]
    private static extern uint MsiDatabaseOpenView(uint database, string sql, out uint view);
    [DllImport("msi.dll")]
    private static extern uint MsiViewExecute(uint view, uint record);
    [DllImport("msi.dll")]
    private static extern uint MsiViewFetch(uint view, out uint record);
    [DllImport("msi.dll", CharSet = CharSet.Unicode)]
    private static extern uint MsiRecordGetString(uint record, uint field, System.Text.StringBuilder buffer, ref uint length);
    [DllImport("msi.dll")]
    private static extern uint MsiCreateRecord(uint fields);
    [DllImport("msi.dll", CharSet = CharSet.Unicode)]
    private static extern uint MsiRecordSetString(uint record, uint field, string value);
    [DllImport("msi.dll", CharSet = CharSet.Unicode)]
    private static extern uint MsiRecordSetStream(uint record, uint field, string path);
    [DllImport("msi.dll", CharSet = CharSet.Unicode)]
    private static extern uint MsiDatabaseApplyTransform(uint database, string path, int errorConditions);
    [DllImport("msi.dll", CharSet = CharSet.Unicode)]
    private static extern uint MsiGetSummaryInformation(uint database, string path, uint updates, out uint summary);
    [DllImport("msi.dll", CharSet = CharSet.Unicode)]
    private static extern uint MsiSummaryInfoGetProperty(uint summary, uint property, out uint type, out int integer, IntPtr time, System.Text.StringBuilder text, ref uint length);
    [DllImport("msi.dll", CharSet = CharSet.Unicode)]
    private static extern uint MsiSummaryInfoSetProperty(uint summary, uint property, uint type, int integer, IntPtr time, string text);
    [DllImport("msi.dll")]
    private static extern uint MsiSummaryInfoPersist(uint summary);
    [DllImport("msi.dll")]
    private static extern uint MsiDatabaseCommit(uint database);
    [DllImport("msi.dll")]
    private static extern uint MsiCloseHandle(uint handle);
}
