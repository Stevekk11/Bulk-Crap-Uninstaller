using System;
using System.IO;
using Klocman.Tools;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BulkCrapUninstallerTests
{
    [TestClass]
    public class DrawingToolsTests
    {
        [TestMethod]
        public void GetSystemIconBytes_ReturnsValidIcoBytes()
        {
            var iconBytes = IconTools.GetSystemIconBytes(IconTools.IdiApplication);

            Assert.IsNotNull(iconBytes);
            Assert.IsGreaterThan(0, iconBytes.Length);
            // ICO header starts with reserved=0x0000, type=0x0001
            Assert.AreEqual(0, iconBytes[0]);
            Assert.AreEqual(0, iconBytes[1]);
            Assert.AreEqual(1, iconBytes[2]);
            Assert.AreEqual(0, iconBytes[3]);
        }

        [TestMethod]
        public void ExtractAssociatedIconBytes_ReturnsBytesForNotepadExe()
        {
            var notepadPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "notepad.exe");
            Assert.IsTrue(File.Exists(notepadPath));

            var iconBytes = IconTools.ExtractAssociatedIconBytes(notepadPath);

            Assert.IsNotNull(iconBytes);
            Assert.IsGreaterThan(0, iconBytes.Length);
        }
    }
}
