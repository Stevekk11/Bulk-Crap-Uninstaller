/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Reflection;
using System.Text;

namespace Klocman.Forms.Tools
{
    public static class PremadeDialogs
    {
        public static Action<Exception> SendErrorAction { get; set; }

        /// <summary>
        /// UI-layer hook invoked by <see cref="GenericError(Exception)"/>. Defaults to console logging in headless contexts.
        /// </summary>
        public static Action<Exception> GenericErrorHandler { get; set; }

        /// <summary>
        /// UI-layer hook invoked by <see cref="GenericError(string, string)"/>.
        /// </summary>
        public static Action<string, string> GenericErrorMessageHandler { get; set; }

        /// <summary>
        ///     Attempt to run the specified command then catch and display any exceptions in a message box.
        ///     True is returned if there were no exceptions thrown.
        /// </summary>
        public static bool StartProcessSafely(string command)
        {
            try
            {
                Process.Start(new ProcessStartInfo(command) { UseShellExecute = true });
                return true;
            }
            catch (Win32Exception)
            {
                // Thrown when user cancels the unverified file execute dialog
            }
            catch (Exception ex)
            {
                GenericError(ex);
            }
            return false;
        }

        /// <summary>
        ///     Attempt to run the specified command then catch and display any exceptions in a message box.
        ///     True is returned if there were no exceptions thrown.
        /// </summary>
        public static bool StartProcessSafely(string command, string arguments)
        {
            try
            {
                Process.Start(new ProcessStartInfo(command, arguments) { UseShellExecute = true });
                return true;
            }
            catch (Win32Exception)
            {
                // Thrown when user cancels the unverified file execute dialog
            }
            catch (Exception ex)
            {
                GenericError(ex);
            }
            return false;
        }

        /// <summary>
        /// Exception that is not sendable to the error report system. This is used for exceptions that are expected to be thrown and don't contain useful information.
        /// </summary>
        public class NotSendableException(string message) : Exception(message);

        /// <summary>
        ///     Show a generic error message with supplied exception info. Shows all inner exceptions and stack traces as well as a
        ///     copy button.
        /// </summary>
        public static void GenericError(Exception ex)
        {
            if (ex == null)
                return;

            Console.WriteLine(@"Showing error message: " + ex);

            if (GenericErrorHandler != null)
            {
                GenericErrorHandler(ex);
                return;
            }

            if (GenericErrorMessageHandler != null)
                GenericErrorMessageHandler(ex.Message, GetExceptionDetailString(ex));
        }

        public static void GenericError(string titleOrMessage, string details)
        {
            if (GenericErrorMessageHandler != null)
            {
                GenericErrorMessageHandler(titleOrMessage, details);
                return;
            }

            Console.WriteLine($@"Error: {titleOrMessage}\n{details}");
        }

        public static string GetExceptionDetailString(Exception ex)
        {
            if (ex == null) return string.Empty;

            var sb = new StringBuilder();
            do
            {
                sb.Append(ex.GetType().FullName);
                sb.Append(" - ");
                sb.AppendLine(ex.Message);
                sb.AppendLine(ex.StackTrace);

                if (ex is ReflectionTypeLoadException rtle)
                {
                    foreach (var loaderEx in rtle.LoaderExceptions)
                    {
                        if (loaderEx != null)
                        {
                            sb.Append("LoaderException: ");
                            sb.AppendLine(loaderEx.ToString());
                        }
                    }
                }

                if (ex.InnerException != null)
                {
                    sb.AppendLine();
                    sb.AppendLine("Inner exception:");
                }

                ex = ex.InnerException;
            } while (ex != null);

            return sb.ToString();
        }
    }
}
