using System;

namespace Klocman.Tools
{
    /// <summary>
    /// Exception that is not sendable to the error report system. This is used for exceptions that are expected to be thrown and don't contain useful information.
    /// </summary>
    public class NotSendableException(string message) : Exception(message);
}
