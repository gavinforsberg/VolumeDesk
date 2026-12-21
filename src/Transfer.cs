using System;
using System.IO;
using System.Threading;

namespace VolumeDesk
{
    internal static class Transfer
    {
        internal static void Copy(string source, string destination, CancellationToken token, Action<int> progress)
        {
            token.ThrowIfCancellationRequested();
            string name = Path.GetFileName(source);
            string target = Path.Combine(destination, name);
            if (File.Exists(target) || Directory.Exists(target))
                throw new IOException("An item named “" + name + "” already exists.");

            // Stage in the destination folder so the final move stays on the same volume.
            string stage = Path.Combine(destination, ".volumedesk-" + Guid.NewGuid().ToString("N") + ".part");
            bool ownsStage = false;
            try
            {
                using (var input = new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.Read))
                using (var output = new FileStream(stage, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    ownsStage = true;
                    byte[] buffer = new byte[256 * 1024];
                    int count;
                    int last = -1;
                    while ((count = input.Read(buffer, 0, buffer.Length)) != 0)
                    {
                        token.ThrowIfCancellationRequested();
                        output.Write(buffer, 0, count);
                        int percent = (int)(input.Position * 100.0 / Math.Max(1, input.Length));
                        if (percent != last)
                        {
                            progress(percent);
                            last = percent;
                        }
                    }
                    output.Flush(true);
                }
                token.ThrowIfCancellationRequested();
                // File.Move also refuses a conflicting name created during the copy.
                File.Move(stage, target);
                ownsStage = false;
            }
            finally
            {
                if (ownsStage) File.Delete(stage);
            }
        }
    }
}
