namespace MdSharp.Cli;

/// <summary>A usage or input error: nothing is generated and the exit code is 2.</summary>
internal sealed class InputException(string message) : Exception(message);
