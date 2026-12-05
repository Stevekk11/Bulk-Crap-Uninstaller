/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
*/

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using Klocman;

namespace WinUpdateHelper
{
    internal static class UpdateManager
    {
        private enum OperationResultCode
        {
            orcNotStarted = 0,
            orcInProgress = 1,
            orcSucceeded = 2,
            orcSucceededWithErrors = 3,
            orcFailed = 4,
            orcAborted = 5
        }

        private static dynamic CreateComObject(string progId)
        {
            var type = Type.GetTypeFromProgID(progId, throwOnError: true)!;
            return Activator.CreateInstance(type)!;
        }

        public static void UninstallUpdate(string updateId)
        {
            Console.WriteLine("Scanning updates...");
            dynamic wuaSession = CreateComObject("Microsoft.Update.Session");
            dynamic wuaSearcher = wuaSession.CreateUpdateSearcher();
            dynamic wuaSearch =
                wuaSearcher.Search($"Type='Software' and IsInstalled=1 and UpdateID='{updateId}' and IsPresent=1");
            var updates = ((IEnumerable)wuaSearch.Updates).Cast<dynamic>().ToList();
            if (!updates.Any())
                throw new ArgumentException("Selected update was not found");
            var uninstallable = updates.Where(x => (bool)x.IsUninstallable).ToList();
            if (!uninstallable.Any())
                throw new ArgumentException("Selected update is not uninstallable");

            dynamic wuaInstaller = wuaSession.CreateUpdateInstaller();
            wuaInstaller.Updates = CreateComObject("Microsoft.Update.UpdateColl");
            foreach (var update in uninstallable)
                wuaInstaller.Updates.Add(update);

            Console.WriteLine("Uninstalling " + string.Join("; ", uninstallable.Select(x => (string)x.Title)) + "...");
            WaitForInstallerBusy(wuaInstaller);
            dynamic result = wuaInstaller.Uninstall();
            WaitForInstallerBusy(wuaInstaller);

            switch ((OperationResultCode)(int)result.ResultCode)
            {
                case OperationResultCode.orcNotStarted:
                    throw new ArgumentException("Selected update is not uninstallable");
                case OperationResultCode.orcInProgress:
                    break;
                case OperationResultCode.orcSucceeded:
                    break;
                case OperationResultCode.orcSucceededWithErrors:
                    break;
                case OperationResultCode.orcFailed:
                    throw new COMException("Selected update is not uninstallable", (int)result.HResult);
                case OperationResultCode.orcAborted:
                    throw new OperationCanceledException("Selected update is not uninstallable");
            }
            Console.WriteLine("Uninstall successful");
        }

        private static void WaitForInstallerBusy(dynamic wuaInstaller)
        {
            var count = 0;
            // Wait for some seconds
            while ((bool)wuaInstaller.IsBusy && count++ < 30) Thread.Sleep(250);
            if (count >= 20)
                throw new TimeoutException("Update installer is busy");
        }

        public static void WriteUpdateList()
        {
            dynamic wuaSession = CreateComObject("Microsoft.Update.Session");
            dynamic wuaSearcher = wuaSession.CreateUpdateSearcher();
            dynamic wuaSearch = wuaSearcher.Search("IsInstalled=1 and IsPresent=1 and Type='Software'");
            var updates = ((IEnumerable)wuaSearch.Updates).Cast<dynamic>().ToList();

            foreach (var update in updates)
            {
                dynamic id = update.Identity;

                var result = HelperTools.KeyValueListToConsoleOutput(new List<KeyValuePair<string, object>>
                {
                    new("UpdateID", (string)id.UpdateID),
                    new("RevisionNumber", (int)id.RevisionNumber),

                    new("Title", (string)update.Title),
                    new("IsUninstallable", (bool)update.IsUninstallable),

                    new("SupportUrl", (string)update.SupportUrl),

                    new("MinDownloadSize", (object)update.MinDownloadSize),
                    new("MaxDownloadSize", (object)update.MaxDownloadSize),
                    new("LastDeploymentChangeTime", (DateTime)update.LastDeploymentChangeTime)
                });

                Console.WriteLine(result);
            }
        }
    }
}
