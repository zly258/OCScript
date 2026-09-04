using System;
using ModelScript.Occt;
using OcctNet;

namespace ModelScript.Smoke
{
    internal static class Program
    {
        private static int Main()
        {
            try
            {
                OcctRuntimeBootstrap.Configure();

                using OcctModelingSession model = new();
                OcctModelShape box = model.MakeBox(10, 20, 30);
                if (!box.IsValid)
                    throw new InvalidOperationException("OCCT native box creation failed.");

                Console.WriteLine("[smoke] OCCT runtime configured and native modeling succeeded.");
                return 0;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine("[smoke] " + exception);
                return 1;
            }
        }
    }
}
