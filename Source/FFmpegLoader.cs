using Celeste.Mod.TASRecorder.Util;
using FFMpegCore;
using Instances;
using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using static FFmpeg.FFmpeg;
using Exception = System.Exception;

namespace Celeste.Mod.TASRecorder;

internal static class FFmpegLoader {
    public const string AvcodecName = "avcodec";
    public const string AvdeviceName = "avdevice";
    public const string AvfilterName = "avfilter";
    public const string AvformatName = "avformat";
    public const string AvutilName = "avutil";
    public const string SwresampleName ="swresample";
    public const string SwscaleName = "swscale";
    public const string FFmpegName = "ffmpeg";

    private const string AvcodecVersion = "63";
    private const string AvdeviceVersion = "63";
    private const string AvfilterVersion = "12";
    private const string AvformatVersion = "63";
    private const string AvutilVersion = "61";
    private const string SwresampleVersion = "7";
    private const string SwscaleVersion = "10";

    #region OS Specific Configuration
    private const string DownloadURL_Windows = "https://github.com/psyGamer/TASRecorder/releases/download/1.8.0/ffmpeg-win-x86_64.zip";
    private const string DownloadURL_Linux = "https://github.com/psyGamer/TASRecorder/releases/download/1.8.0/ffmpeg-linux-x86_64.zip";
    private const string DownloadURL_MacOS = "https://github.com/psyGamer/TASRecorder/releases/download/1.8.0/ffmpeg-osx-x86_64.zip";

    private const string ZipHash_Windows = "fa96d8c1d66bcd6317f6170bf91d96ed";
    private const string ZipHash_Linux = "65f61f02f4488d3f20002ae30109f5da";
    private const string ZipHash_MacOS = "c45dae9759d96271bddf6a58f23e09f5";

    private static readonly (string FileName, string FileHash)[] CacheFiles_Windows = [
        ($"{FFmpegName}.exe",                         "9f6b798e26779a3f187840277b7e82eb"),
        ($"{AvcodecName}-{AvcodecVersion}.dll",       "154fa687f21899f65caeab039df92b1b"),
        ($"{AvdeviceName}-{AvdeviceVersion}.dll",     "21e7212e46f979cd69aad51344c9081e"),
        ($"{AvfilterName}-{AvfilterVersion}.dll",     "5d93de78e52b2363ff134911bde00033"),
        ($"{AvformatName}-{AvformatVersion}.dll",     "83bc44a2864c366ac6d61e3fac25bf92"),
        ($"{AvutilName}-{AvutilVersion}.dll",         "82ffb02dc65637953129f8d27d04546e"),
        ($"{SwresampleName}-{SwresampleVersion}.dll", "0f5581bdf7dbc8a6880bdea1a7cdf1da"),
        ($"{SwscaleName}-{SwscaleVersion}.dll",       "b13a27b07d06cc9070000ca6e72f0bbf"),
    ];
    private static readonly (string FileName, string FileHash)[] CacheFiles_Linux = [
        ($"{FFmpegName}",                               "593a50aa74f19dbac85b5402d4357390"),
        ($"lib{AvcodecName}.so.{AvcodecVersion}",       "027f2f5190f766d1ecbe80f1fbcf9e0e"),
        ($"lib{AvdeviceName}.so.{AvdeviceVersion}",     "82cd7d4d1ef39283bf2465e2504c3eb1"),
        ($"lib{AvfilterName}.so.{AvfilterVersion}",     "1f6fc7c3c3731e6e3da303f1405c8538"),
        ($"lib{AvformatName}.so.{AvformatVersion}",     "d5c7c15bf3e8b82c3dfb3bc853a451d0"),
        ($"lib{AvutilName}.so.{AvutilVersion}",         "7a9ee2c25b32529b93eb0b130e0e4844"),
        ($"lib{SwresampleName}.so.{SwresampleVersion}", "cfcabf55e807f7465710c8d0dde9676e"),
        ($"lib{SwscaleName}.so.{SwscaleVersion}",       "df4175f2b0190a9c035103810933ac3c"),
    ];
    private static readonly (string FileName, string FileHash)[] CacheFiles_MacOS = [
        ($"{FFmpegName}",                                  "9922ad0965cdb06d329f4674d7f339c1"),
        ($"lib{AvcodecName}.{AvcodecVersion}.dylib",       "9aa690db215368ad6549f970aae695de"),
        ($"lib{AvdeviceName}.{AvdeviceVersion}.dylib",     "4522e669f61eb33014c84d847d547a45"),
        ($"lib{AvfilterName}.{AvfilterVersion}.dylib",     "33cd7cd32d916c0c9df2ac4257162a5a"),
        ($"lib{AvformatName}.{AvformatVersion}.dylib",     "cd1c74281d555a4f97a1c86f5c321195"),
        ($"lib{AvutilName}.{AvutilVersion}.dylib",         "c0efbce6b1fb63c00a0e4890e1e63b59"),
        ($"lib{SwresampleName}.{SwresampleVersion}.dylib", "f44f5debabd3577685014e023d53e096"),
        ($"lib{SwscaleName}.{SwscaleVersion}.dylib",       "999bae317bd15ebbf9738b391ad36beb"),
    ];

    private static string DownloadPath_Windows => Path.Combine(InstallPath, "ffmpeg-win-x86_64.zip");
    private static string DownloadPath_Linux => Path.Combine(InstallPath, "ffmpeg-linux-x86_64.zip");
    private static string DownloadPath_MacOS => Path.Combine(InstallPath, "ffmpeg-osx-x86_64.zip");

    private static string InstallPath => Path.Combine(Everest.Loader.PathCache, "TASRecorder");

#pragma warning disable CS8524 // The switch expression does not handle some values of its input type (it is not exhaustive) involving an unnamed enum value.
    private static string DownloadURL => OSUtil.Current switch {
        OS.Windows => DownloadURL_Windows,
        OS.Linux => DownloadURL_Linux,
        OS.MacOS => DownloadURL_MacOS,
    };
    private static string ZipHash => OSUtil.Current switch {
        OS.Windows => ZipHash_Windows,
        OS.Linux => ZipHash_Linux,
        OS.MacOS => ZipHash_MacOS,
    };

    private static (string FileName, string FileHash)[] CacheFiles => OSUtil.Current switch {
        OS.Windows => CacheFiles_Windows,
        OS.Linux => CacheFiles_Linux,
        OS.MacOS => CacheFiles_MacOS,
    };

    private static string DownloadPath => OSUtil.Current switch {
        OS.Windows => DownloadPath_Windows,
        OS.Linux => DownloadPath_Linux,
        OS.MacOS => DownloadPath_MacOS,
    };
#pragma warning restore CS8524 // The switch expression does not handle some values of its input type (it is not exhaustive) involving an unnamed enum value.

    #endregion

    private static bool _usingSystemBinary;
    private static bool _binaryInstalled;
    private static bool _libraryInstalled;
    private static bool _validated;
    private static Task? _validationTask;

    internal static string BinaryPath => _usingSystemBinary ? string.Empty : InstallPath;
    internal static bool BinaryInstalled {
        get {
            if (_validated) return _binaryInstalled;

            _validationTask ??= Validate();
            Log.Debug("Waiting for validation to finish...");
            _validationTask.Wait();
            Log.Debug("Validation wait finished");

            return _binaryInstalled;
        }
    }
    internal static bool LibraryInstalled {
        get {
            if (_validated) return _libraryInstalled;

            _validationTask ??= Validate();
            Log.Debug("Waiting for validation to finish...");
            _validationTask.Wait();
            Log.Debug("Validation wait finished");

            return _libraryInstalled;
        }
    }

    private static IntPtr AvcodecLibrary = IntPtr.Zero;
    private static IntPtr AvdeviceLibrary = IntPtr.Zero;
    private static IntPtr AvfilterLibrary = IntPtr.Zero;
    private static IntPtr AvformatLibrary = IntPtr.Zero;
    private static IntPtr AvutilLibrary = IntPtr.Zero;
    private static IntPtr SwresampleLibrary = IntPtr.Zero;
    private static IntPtr SwscaleLibrary = IntPtr.Zero;

    internal static void Load() {
        NativeLibrary.SetDllImportResolver(typeof(TASRecorderModule).Assembly, FFmpegDLLResolver);
    }

    public static void ValidateIfRequired() {
        if (_validated) return;
        _validationTask = Validate();
    }
    private static Task Validate() => Task.Run(() => {
        try {
            // First, check for a system install
            Log.Debug("Attempting to load system FFmpeg libraries...");
            try {
                AvcodecLibrary    = LoadLibrary(GetOSLibraryName(AvcodecName, AvcodecVersion));
                AvdeviceLibrary   = LoadLibrary(GetOSLibraryName(AvdeviceName, AvdeviceVersion));
                AvfilterLibrary   = LoadLibrary(GetOSLibraryName(AvfilterName, AvfilterVersion));
                AvformatLibrary   = LoadLibrary(GetOSLibraryName(AvformatName, AvformatVersion));
                AvutilLibrary     = LoadLibrary(GetOSLibraryName(AvutilName, AvutilVersion));
                SwresampleLibrary = LoadLibrary(GetOSLibraryName(SwresampleName, SwresampleVersion));
                SwscaleLibrary    = LoadLibrary(GetOSLibraryName(SwscaleName, SwscaleVersion));

                // Flags are enabled early, so that the library resolver doesn't hang
                // They are reset on failure
                _validated = true;
                _libraryInstalled = true;

                // Actually verify that they are linked and have the correct major version
                bool invalid = false;
                invalid |= CheckLibraryVersion(AvcodecName, avcodec_version(), uint.Parse(AvcodecVersion));
                invalid |= CheckLibraryVersion(AvdeviceName, avdevice_version(), uint.Parse(AvdeviceVersion));
                invalid |= CheckLibraryVersion(AvfilterName, avfilter_version(), uint.Parse(AvfilterVersion));
                invalid |= CheckLibraryVersion(AvformatName, avformat_version(), uint.Parse(AvformatVersion));
                invalid |= CheckLibraryVersion(AvutilName, avutil_version(), uint.Parse(AvutilVersion));
                invalid |= CheckLibraryVersion(SwresampleName, swresample_version(), uint.Parse(SwresampleVersion));
                invalid |= CheckLibraryVersion(SwscaleName, swscale_version(), uint.Parse(SwscaleVersion));
                if (invalid)
                    throw new Exception("System FFmpeg libraries invalid");

                Log.Info("Successfully loaded system FFmpeg libraries.");
            } catch (Exception ex) {
                NativeLibrary.Free(AvcodecLibrary);
                NativeLibrary.Free(AvdeviceLibrary);
                NativeLibrary.Free(AvfilterLibrary);
                NativeLibrary.Free(AvformatLibrary);
                NativeLibrary.Free(AvutilLibrary);
                NativeLibrary.Free(SwresampleLibrary);
                NativeLibrary.Free(SwscaleLibrary);

                _libraryInstalled = false;

                Log.Debug("Loading system FFmpeg libraries failed! Trying cache...");
                Log.Debug($"  => {ex.GetType().FullName}: {ex.Message}");
            } finally {
                _validated = false;
            }

            Log.Debug("Attempting to load system FFmpeg binary...");
            try {
                // Check if the binary works
                var versionOutput = Instance.Finish(GlobalFFOptions.GetFFMpegBinaryPath(), "-version").OutputData;

                // Example Output:

                // ffmpeg version 9.0.1 Copyright (c) 2000-2026 the FFmpeg developers
                // built with gcc 15.2.0 (crosstool-NG 1.28.0)
                // configuration: ...
                // libavutil      61.  1.101 / 61.  1.101
                // libavcodec     63.  1.101 / 63.  1.101
                // libavformat    63.  1.101 / 63.  1.101
                // libavdevice    63.  1.101 / 63.  1.101
                // libavfilter    12.  1.101 / 12.  1.101
                // libswscale     10.  1.101 / 10.  1.101
                // libswresample   7.  1.101 /  7.  1.101

                bool outdated = false;
                for (int i = 0; i < versionOutput.Count; i++) {
                    if (i is 1 or 2) continue; // Skip compile options

                    string line = versionOutput[i];
                    Log.Debug(line);

                    int slashIdx = line.IndexOf('/');
                    if (slashIdx < 0) {
                        // Skip non-version lines
                        continue;
                    }

                    string libraryName = line.Split(' ')[0];
                    string libraryVersion = line[libraryName.Length..slashIdx].Trim();

                    uint minVersion = uint.Parse(libraryName switch {
                        $"lib{AvcodecName}" => AvcodecVersion,
                        $"lib{AvdeviceName}" => AvdeviceVersion,
                        $"lib{AvfilterName}" => AvfilterVersion,
                        $"lib{AvformatName}" => AvformatVersion,
                        $"lib{AvutilName}" => AvutilVersion,
                        $"lib{SwresampleName}" => SwresampleVersion,
                        $"lib{SwscaleName}" => SwscaleVersion,
                        _ => "0",
                    });

                    outdated |= CheckBinaryVersion(libraryName, libraryVersion, minVersion);
                }

                if (outdated)
                    throw new Exception("System FFmpeg binary outdated");

                _binaryInstalled = true;
                _usingSystemBinary = true;

                Log.Info("Successfully loaded system FFmpeg binary.");
            } catch (Exception ex) {
                Log.Debug("Loading system FFmpeg binary failed! Trying cache...");
                Log.Debug($"  => {ex.GetType().FullName}: {ex.Message}");
            }

            if (_libraryInstalled && _binaryInstalled) {
                // We have a fully working install
                _validated = true;
                return;
            }

            if (!VerifyCache()) {
                Log.Debug("Invalid cache! Reinstalling...");

                if (Directory.Exists(InstallPath))
                    DeleteInstallDirectory();

                if (!InstallFFmpeg()) {
                    Log.Error("Failed to reinstall FFmpeg! Starting without FFmpeg.");
                    return;
                }

                if (!LoadLibrariesFromCache()) {
                    Log.Error("Failed to load FFmpeg libraries from Cache! Starting without FFmpeg libraries.");
                }
            }

            // The same as above, except use the libraries/binary from the cache instead

            if (!_libraryInstalled) {
                try {
                    _validated = true;
                    _libraryInstalled = true;

                    Log.Debug($"{AvcodecName} cache-library v{GetVersionString(avcodec_version())}");
                    Log.Debug($"{AvdeviceName} cache-library v{GetVersionString(avdevice_version())}");
                    Log.Debug($"{AvfilterName} cache-library v{GetVersionString(avfilter_version())}");
                    Log.Debug($"{AvformatName} cache-library v{GetVersionString(avformat_version())}");
                    Log.Debug($"{AvutilName} cache-library v{GetVersionString(avutil_version())}");
                    Log.Debug($"{SwresampleName} cache-library v{GetVersionString(swresample_version())}");
                    Log.Debug($"{SwscaleName} cache-library v{GetVersionString(swscale_version())}");

                    Log.Debug("Successfully loaded FFMpeg libraries from cache.");
                } catch (Exception ex) {
                    Log.Error("Failed linking against FFmpeg libraries! Starting without FFmpeg libraries.");
                    Log.Error($"  => {ex.GetType().FullName}: {ex.Message}");

                    _libraryInstalled = false;
                } finally {
                    _validated = false;
                }
            }

            if (!_binaryInstalled) {
                try {
                    var res = Instance.Finish(GlobalFFOptions.GetFFMpegBinaryPath(new FFOptions { BinaryFolder = InstallPath }), "-version");
                    if (res.ExitCode != 0)
                        throw new Exception($"FFmpeg binary exited with non-zero exit code: {string.Join(Environment.NewLine, res.ErrorData)}");

                    _binaryInstalled = true;

                    Log.Debug("Successfully loaded FFmpeg binary from cache.");
                } catch (Exception ex) {
                    Log.Error("Failed executing FFmpeg binary! Starting without FFmpeg binary.");
                    Log.Error($"  => {ex.GetType().FullName}: {ex.Message}");
                }
            }
        } catch (Exception ex) {
            Log.Error("FFmpeg validation failed! Starting without FFmpeg.");
            Log.Error($"  => {ex.GetType().FullName}: {ex.Message}");
        } finally {
            _validated = true;
            _validationTask = null;
        }
    });

    private static bool VerifyCache() {
        Log.Debug("Verifying cache...");

        Log.Debug("Checking for install directory...");
        if (!Directory.Exists(InstallPath)) {
            Log.Debug($"Install directory ({InstallPath}) not found!");
            return false;
        }

        // TODO: There might be more checks required for other platforms
        var files = Directory.GetFiles(InstallPath)
            .Select(Path.GetFileName)
            .Where(file => file is not null)
            .Select(x => x!)
            .Where(file => !file.StartsWith(".fuse_hidden")); // Linux

        using var md5 = MD5.Create();

        foreach (string file in files) {
            int fileIndex = Array.FindIndex(CacheFiles, tuple => tuple.Item1 == file);
            if (fileIndex < 0) {
                Log.Warn($"Unknown file found in cache: {file}");
                continue;
            }

            string targetHash = CacheFiles[fileIndex].Item2;

            using var fs = File.OpenRead(Path.Combine(InstallPath, file));
            string actualHash = BitConverter.ToString(md5.ComputeHash(fs)).Replace("-", "").ToLowerInvariant();

            if (!targetHash.Equals(actualHash, StringComparison.OrdinalIgnoreCase)) {
                Log.Debug($"Invalid checksum for file '{file}': Expected {targetHash}, got {actualHash}");
                return false;
            }

            Log.Verbose($"File '{file}' has a valid checksum: {actualHash}");
        }

        // Try to load the libraries to check they're working.
        if (!_libraryInstalled && !LoadLibrariesFromCache()) return false;

        // Try to execute the binary
        if (!_binaryInstalled) {
            try {
                var res = Instance.Finish(GlobalFFOptions.GetFFMpegBinaryPath(new FFOptions { BinaryFolder = InstallPath }), "-version");
                if (res.ExitCode != 0)
                    throw new Exception($"FFmpeg binary exited with non-zero exit code: {string.Join(Environment.NewLine, res.ErrorData)}");
            } catch (Exception ex) {
                Log.Debug("Failed to execute binary from cache!");
                Log.Debug($"  => {ex.GetType().FullName}: {ex.Message}");

                return false;
            }
        }

        return true;
    }

    private static bool InstallFFmpeg() {
        try {
            Log.Info($"Downloading FFmpeg from '{DownloadURL}'...");
            using (HttpClient client = new()) {
                client.Timeout = TimeSpan.FromMinutes(5);
                using var res = client.GetAsync(DownloadURL).GetAwaiter().GetResult();

                string? path = Path.GetDirectoryName(DownloadPath);
                if (path != null && !Directory.Exists(path))
                    Directory.CreateDirectory(path);

                using var fs = File.OpenWrite(DownloadPath);
                res.Content.CopyTo(fs, null, CancellationToken.None);
            }
            if (!File.Exists(DownloadPath)) {
                Log.Error("Download failed! The ZIP file went missing.");
                return false;
            }
            Log.Info("Finished downloading FFmpeg.");

            using var md5 = MD5.Create();

            // Verify downloaded .zip
            using (var fs = File.OpenRead(DownloadPath)) {
                string hash = BitConverter.ToString(md5.ComputeHash(fs)).Replace("-", "").ToLowerInvariant();
                if (!ZipHash.Equals(hash, StringComparison.OrdinalIgnoreCase)) {
                    Log.Error($"Installing FFmpeg failed - Invalid checksum for ZIP file: Expected {ZipHash}, got {hash}");
                    return false;
                }
                Log.Verbose($"ZIP has a valid checksum: {hash}");
            }

            Log.Info($"Extracting '{DownloadPath}' into '{InstallPath}'...");
            ZipFile.ExtractToDirectory(DownloadPath, InstallPath);
            Log.Info("Successfully extracted FFmpeg.");

            // Cleanup ZIP
            if (File.Exists(DownloadPath))
                File.Delete(DownloadPath);

            // Verify downloaded files
            foreach (var library in CacheFiles) {
                using var fs = File.OpenRead(Path.Combine(InstallPath, library.FileName));
                string hash = BitConverter.ToString(md5.ComputeHash(fs)).Replace("-", "").ToLowerInvariant();
                if (!library.FileHash.Equals(hash, StringComparison.OrdinalIgnoreCase)) {
                    Log.Error($"Installing FFmpeg failed - Invalid checksum for {library.FileName}: Expected {library.FileHash}, got {hash}");
                    return false;
                }
                Log.Verbose($"File '{library.FileName}' has a valid checksum: {hash}");
            }

            // Make binary executable
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux) || RuntimeInformation.IsOSPlatform(OSPlatform.OSX)) {
                if (!ExecuteCommand(["chmod", "+x", Path.Combine(InstallPath, "ffmpeg")])) {
                    Log.Error($"Installing FFmpeg failed - Couldn't make FFmpeg binary executable");
                    return false;
                }
            }
            // Clear code-signing flags
            if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX)) {
                foreach ((string file, _) in CacheFiles) {
                    if (!ExecuteCommand(["xattr", "-c", Path.Combine(InstallPath, file)])) {
                        Log.Error($"Installing FFmpeg failed - Couldn't clear attributes of '{file}'");
                        return false;
                    }
                }
            }

            return true;
        } catch (Exception ex) {
            Log.Error("Installing FFmpeg libraries failed!");
            Log.Error($"  => {ex.GetType().FullName}: {ex.Message}");
            return false;
        }
    }

    private static bool ExecuteCommand(string[] parameters) {
        var startInfo = new ProcessStartInfo(parameters[0]) {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (string param in parameters[1..]) {
            startInfo.ArgumentList.Add(param);
        }

        var proc = Process.Start(startInfo)!;
        proc.WaitForExit();

        string? line;
        if (proc.ExitCode != 0) {
            while ((line = proc.StandardOutput.ReadLine()) != null) {
                Log.Info(line);
            }
            while ((line = proc.StandardError.ReadLine()) != null) {
                Log.Error(line);
            }
        } else {
            while ((line = proc.StandardOutput.ReadLine()) != null) {
                Log.Debug(line);
            }
        }

        return proc.ExitCode == 0;
    }

    private static bool LoadLibrariesFromCache() {
        Log.Debug("Trying to load libraries from cache...");
        try {
            AvcodecLibrary    = LoadLibrary(Path.Combine(InstallPath, GetOSLibraryName(AvcodecName, AvcodecVersion)));
            AvdeviceLibrary   = LoadLibrary(Path.Combine(InstallPath, GetOSLibraryName(AvdeviceName, AvdeviceVersion)));
            AvfilterLibrary   = LoadLibrary(Path.Combine(InstallPath, GetOSLibraryName(AvfilterName, AvfilterVersion)));
            AvformatLibrary   = LoadLibrary(Path.Combine(InstallPath, GetOSLibraryName(AvformatName, AvformatVersion)));
            AvutilLibrary     = LoadLibrary(Path.Combine(InstallPath, GetOSLibraryName(AvutilName, AvutilVersion)));
            SwresampleLibrary = LoadLibrary(Path.Combine(InstallPath, GetOSLibraryName(SwresampleName, SwresampleVersion)));
            SwscaleLibrary    = LoadLibrary(Path.Combine(InstallPath, GetOSLibraryName(SwscaleName, SwscaleVersion)));

            return true;
        } catch (Exception ex) {
            NativeLibrary.Free(AvcodecLibrary);
            NativeLibrary.Free(AvdeviceLibrary);
            NativeLibrary.Free(AvfilterLibrary);
            NativeLibrary.Free(AvformatLibrary);
            NativeLibrary.Free(AvutilLibrary);
            NativeLibrary.Free(SwresampleLibrary);
            NativeLibrary.Free(SwscaleLibrary);

            Log.Debug("Failed to load libraries from cache!");
            Log.Debug($"  => {ex.GetType().FullName}: {ex.Message}");

            return false;
        }
    }

    private static nint FFmpegDLLResolver(string libraryName, Assembly assembly, DllImportSearchPath? searchPath) {
        if (!LibraryInstalled) return IntPtr.Zero;

        return libraryName switch {
            $"{AvcodecName}-{AvcodecVersion}" => AvcodecLibrary,
            $"{AvdeviceName}-{AvdeviceVersion}" => AvdeviceLibrary,
            $"{AvfilterName}-{AvfilterVersion}" => AvfilterLibrary,
            $"{AvformatName}-{AvformatVersion}" => AvformatLibrary,
            $"{AvutilName}-{AvutilVersion}" => AvutilLibrary,
            $"{SwresampleName}-{SwresampleVersion}" => SwresampleLibrary,
            $"{SwscaleName}-{SwscaleVersion}" => SwscaleLibrary,
            _ => IntPtr.Zero,
        };
    }

    private static IntPtr LoadLibrary(string libraryName) {
        Log.Debug($"Loading '{libraryName}'...");
        return NativeLibrary.Load(libraryName);
    }

    // The installation directory is still used by Everest, so we can only delete the contents
    private static void DeleteInstallDirectory() {
        foreach (string file in Directory.GetFiles(InstallPath)) {
            try {
                File.Delete(file);
            } catch (IOException ex) {
                Log.Error($"Failed to delete '{file}' from cache.");
                Log.Error($"  => {ex.GetType().FullName}: {ex.Message}");
            }
        }
    }

#pragma warning disable CS8524 // The switch expression does not handle some values of its input type (it is not exhaustive) involving an unnamed enum value.
    private static string GetOSLibraryName(string name, string version) => OSUtil.Current switch {
        OS.Windows => $"{name}-{version}.dll",
        OS.Linux => $"lib{name}.so.{version}",
        OS.MacOS => $"lib{name}.{version}.dylib",
    };
#pragma warning restore CS8524 // The switch expression does not handle some values of its input type (it is not exhaustive) involving an unnamed enum value.

    private static bool CheckLibraryVersion(string name, uint currVersion, uint targetMajorVersion) {
        uint currMajor = AV_VERSION_MAJOR(currVersion);

        if (currMajor < targetMajorVersion) {
            Log.Warn($"{name} system-library v{GetVersionString(currVersion)}: Major version is older than {targetMajorVersion}");
            return true;
        }
        if (currMajor > targetMajorVersion) {
            Log.Warn($"{name} system-library v{GetVersionString(currVersion)}: Major version is newer than {targetMajorVersion}");
            return true;
        }

        Log.Debug($"{name} system-library v{GetVersionString(currVersion)}: Major version matches target");
        return false;
    }

    private static bool CheckBinaryVersion(string name, string versionText, uint minMajorVersion) {
        string[] parts = versionText.Split('.', '/');
        if (parts.Length != 3) {
            Log.Warn($"{name} system-binary v{versionText}: Invalid version format");
            return true;
        }

        bool invalid = false;
        invalid |= !uint.TryParse(parts[0].Trim(), out uint major);
        invalid |= !uint.TryParse(parts[1].Trim(), out uint minor);
        invalid |= !uint.TryParse(parts[2].Trim(), out uint micro);
        if (invalid) {
            Log.Warn($"{name} binary v{versionText}: Invalid version format");
            return true;
        }

        int version = AV_VERSION_INT(major, minor, micro);
        if (version < minMajorVersion) {
            Log.Warn($"{name} binary v{versionText}: Major version is older than {minMajorVersion}");
            return true;
        }

        Log.Debug($"{name} binary v{version}: Major version satisfies target");
        return false;
    }

    public static string GetVersionString(uint version) {
        uint major = version >> 16;
        uint minor = (version >> 8) & 0xF;
        uint micro = version & 0x0F;

        return $"{major}.{minor}.{micro}";
    }
}
