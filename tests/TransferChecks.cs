using System;
using System.IO;
using System.Linq;
using System.Threading;
using VolumeDesk;

internal static class TransferChecks
{
    private static void Check(bool passed, string description)
    {
        if (!passed) throw new Exception("Failed: " + description);
        Console.WriteLine("Passed: " + description);
    }

    private static void Main()
    {
        string root = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "VolumeDesk-" + Guid.NewGuid())).FullName;
        try
        {
            string pc = Directory.CreateDirectory(Path.Combine(root, "pc")).FullName;
            string volume = Directory.CreateDirectory(Path.Combine(root, "volume")).FullName;
            string back = Directory.CreateDirectory(Path.Combine(root, "back")).FullName;
            const string name = "Résumé 📷.bin";
            string source = Path.Combine(pc, name);
            string target = Path.Combine(volume, name);
            byte[] bytes = new byte[1080000];
            new Random(71).NextBytes(bytes);
            File.WriteAllBytes(source, bytes);
            Transfer.Copy(source, volume, CancellationToken.None, delegate { });
            Transfer.Copy(target, back, CancellationToken.None, delegate { });
            Check(File.ReadAllBytes(Path.Combine(back, name)).SequenceEqual(bytes), "round trip with a Unicode filename");

            File.WriteAllText(source, "new data");
            try
            {
                Transfer.Copy(source, volume, CancellationToken.None, delegate { });
                throw new Exception("Unexpected overwrite");
            }
            catch (IOException)
            {
                Check(File.ReadAllBytes(target).SequenceEqual(bytes), "existing file preserved");
            }

            File.Delete(target);
            File.WriteAllBytes(source, bytes);
            using (var stop = new CancellationTokenSource())
            {
                try
                {
                    Transfer.Copy(source, volume, stop.Token, delegate { stop.Cancel(); });
                    throw new Exception("Expected cancellation");
                }
                catch (OperationCanceledException)
                {
                    Check(!Directory.EnumerateFileSystemEntries(volume).Any(), "cancellation cleans up staging files");
                }
            }
            try
            {
                Transfer.Copy(source, volume, CancellationToken.None, delegate
                {
                    if (!File.Exists(target)) File.WriteAllText(target, "concurrent");
                });
                throw new Exception("Unexpected overwrite");
            }
            catch (IOException)
            {
                Check(File.ReadAllText(target) == "concurrent" && Directory.GetFiles(volume).Length == 1,
                    "competing writer preserved");
            }
            File.WriteAllText(Path.Combine(pc, "empty"), "");
            Transfer.Copy(Path.Combine(pc, "empty"), volume, CancellationToken.None, delegate { });
            Check(new FileInfo(Path.Combine(volume, "empty")).Length == 0, "empty file");
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }
}
