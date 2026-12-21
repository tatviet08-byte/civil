using System;

namespace RoadTcvn.Core.Import;

public sealed class ImportException : Exception
{
    public ImportException(int lineNumber, string message)
        : base($"Dòng {lineNumber}: {message}")
    {
        LineNumber = lineNumber;
    }

    public int LineNumber { get; }
}
