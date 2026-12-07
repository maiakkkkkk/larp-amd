using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace LarpSetup;

/// <summary>What this pack's <c>larp.exe</c> can do, read from the strings it
/// carries. A value the binary does not know is refused by the layer, and the
/// file then keeps what the game wrote: offering it would be a lie.</summary>
public sealed class Capabilities
{
    public bool Mvfg { get; private init; }
    public bool Xess { get; private init; }
    public bool Ditto { get; private init; }
    public bool Known { get; private init; }

    public static Capabilities Read(string exe)
    {
        if (!File.Exists(exe))
        {
            return new Capabilities { Known = false };
        }
        try
        {
            var bytes = File.ReadAllBytes(exe);
            bool Has(string token) => IndexOf(bytes, Encoding.ASCII.GetBytes(token)) >= 0;
            return new Capabilities
            {
                Mvfg = Has("mvfg") || Has("MVFG"),
                Xess = Has("xess") || Has("XeSS") || Has("XESS"),
                Ditto = Has("dittosr") || Has("DittoSR"),
                Known = true,
            };
        }
        catch
        {
            return new Capabilities { Known = false };
        }
    }

    private static int IndexOf(byte[] haystack, byte[] needle)
    {
        for (var i = 0; i + needle.Length <= haystack.Length; i++)
        {
            var found = true;
            for (var j = 0; j < needle.Length; j++)
            {
                if (haystack[i + j] != needle[j])
                {
                    found = false;
                    break;
                }
            }
            if (found)
            {
                return i;
            }
        }
        return -1;
    }

    /// <summary>The generators to offer, in the order the layer's own menu has
    /// them. An unknown pack keeps all of them: the file is the user's.</summary>
    public List<string> Generators()
    {
        var list = new List<string> { "default" };
        if (!Known || Mvfg)
        {
            list.Add("mvfg");
        }
        list.Add("fsr");
        if (!Known || Xess)
        {
            list.Add("xess");
        }
        list.Add("dlss");
        if (!Known || Ditto)
        {
            list.Add("dittosr");
        }
        return list;
    }
}
