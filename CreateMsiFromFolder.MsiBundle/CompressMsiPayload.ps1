<#
.SYNOPSIS
Compresses the localized MSI for embedding in the native setup executable.

.PARAMETER strInputPath
Path to the complete, localized MSI.

.PARAMETER strOutputPath
Destination for the Windows Compression API buffer. The buffer carries the original size
and is read by MsiLauncher.inl with the same LZMS algorithm.
#>
param(
    [Parameter(Mandatory)]
    [Alias('InputPath')]
    [string]$strInputPath,

    [Parameter(Mandatory)]
    [Alias('OutputPath')]
    [string]$strOutputPath
)

$ErrorActionPreference = 'Stop'

[string]$strCompressionInterop = @'
using System;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;

public static class MsiPayloadCompression
{
    private const uint Lzms = 5;
    private const int InsufficientBuffer = 122;

    public static void Pack(string inputPath, string outputPath)
    {
        byte[] source = File.ReadAllBytes(inputPath);
        IntPtr compressor;
        if (!CreateCompressor(Lzms, IntPtr.Zero, out compressor))
            throw new Win32Exception(Marshal.GetLastWin32Error());

        try
        {
            UIntPtr sourceSize = (UIntPtr)source.Length;
            UIntPtr capacity;
            bool result = Compress(compressor, source, sourceSize, null, UIntPtr.Zero, out capacity);
            int error = Marshal.GetLastWin32Error();
            if (result || error != InsufficientBuffer || capacity == UIntPtr.Zero)
                throw new Win32Exception(error, "Could not determine the compressed MSI size.");

            byte[] compressed = new byte[checked((int)capacity.ToUInt64())];
            UIntPtr written;
            if (!Compress(compressor, source, sourceSize, compressed, capacity, out written))
                throw new Win32Exception(Marshal.GetLastWin32Error());

            using (FileStream output = File.Create(outputPath))
                output.Write(compressed, 0, checked((int)written.ToUInt64()));
        }
        finally
        {
            CloseCompressor(compressor);
        }
    }

    [DllImport("cabinet.dll", SetLastError = true)]
    private static extern bool CreateCompressor(uint algorithm, IntPtr allocator, out IntPtr compressor);

    [DllImport("cabinet.dll", SetLastError = true)]
    private static extern bool Compress(IntPtr compressor, byte[] input, UIntPtr inputSize,
                                        [Out] byte[] output, UIntPtr outputSize, out UIntPtr written);

    [DllImport("cabinet.dll")]
    private static extern bool CloseCompressor(IntPtr compressor);
}
'@
Add-Type -TypeDefinition $strCompressionInterop
[MsiPayloadCompression]::Pack($strInputPath, $strOutputPath)
