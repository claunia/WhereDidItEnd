using WhereDidItEnd.Models;

namespace WhereDidItEnd.Services;

internal sealed class ProgressAccumulator
{
    private static readonly long   ThrottleMs = 150;
    private readonly        object _lock      = new();
    private                 ulong  _bytesDiscovered, _bytesProcessed;
    private                 long   _filesDiscovered, _filesProcessed;
    private                 long   _lastReportTicks;
    private                 ulong  _totalBytes;
    private                 long   _totalFiles;

    public long FilesProcessed  => Interlocked.Read(ref _filesProcessed);
    public long FilesDiscovered => Interlocked.Read(ref _filesDiscovered);
    public long TotalFiles      => Interlocked.Read(ref _totalFiles);

    public ulong BytesProcessed
    {
        get
        {
            lock(_lock)
            {
                return _bytesProcessed;
            }
        }
    }

    public ulong TotalBytes
    {
        get
        {
            lock(_lock)
            {
                return _totalBytes;
            }
        }
    }

    public void AddFileDiscovered(ulong size)
    {
        Interlocked.Increment(ref _filesDiscovered);

        lock(_lock)
        {
            _bytesDiscovered += size;
        }
    }

    public void FinalizeDiscovery()
    {
        lock(_lock)
        {
            _totalFiles = Interlocked.Read(ref _filesDiscovered);
            _totalBytes = _bytesDiscovered;
        }
    }

    public void AddBytesProcessed(ulong n)
    {
        lock(_lock)
        {
            _bytesProcessed += n;
        }
    }

    public void IncrementFilesProcessed()
    {
        Interlocked.Increment(ref _filesProcessed);
    }

    public void MaybeReport(IProgress<ScanProgress> progress, Func<ScanProgress> factory, bool force = false)
    {
        long now          = Environment.TickCount64;
        var  shouldReport = false;

        lock(_lock)
        {
            if(force || now - _lastReportTicks >= ThrottleMs)
            {
                _lastReportTicks = now;
                shouldReport     = true;
            }
        }

        if(shouldReport) progress.Report(factory());
    }
}