using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Tl.Unity;
using Tl.Unity.Editor;
using UnityEditor;
using UnityEngine;

public static class TlMenuProbe
{
    static Dictionary<string, string> Sources()
    {
        var wanted = TlMenuStubFiles.Wanted();
        if (wanted.Count == 0)
            throw new InvalidOperationException("Tl menu probe: no generated menu types requested");
        foreach (var pair in wanted)
        {
            var path = Path.Combine(TlMenuStubFiles.Folder, "TlMenus", pair.Key);
            if (!File.Exists(path) || !File.ReadAllBytes(path).SequenceEqual(Encoding.UTF8.GetBytes(pair.Value)))
                throw new InvalidOperationException("Tl menu probe: missing or different source " + pair.Key);
        }
        return wanted;
    }

    static void RequireIdle()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            throw new InvalidOperationException("Tl menu probe: Editor compilation or import still in progress");
    }

    public static void Generate()
    {
        TlMenuStubFiles.Sync();
        Debug.Log("TL-MENU-PROBE generated count=" + Sources().Count);
    }

    public static void RequireReady()
    {
        RequireIdle();
        if (TlMenuStubFiles.Sync())
            throw new InvalidOperationException("Tl menu probe: sources changed after generation phase");
        RequireIdle();
        var wanted = Sources();
        var expected = new HashSet<string>(wanted.Keys.Select(key => "Tl.Generated." + Path.GetFileNameWithoutExtension(key)), StringComparer.Ordinal);
        var actual = new HashSet<string>(StringComparer.Ordinal);
        void Add(Type type)
        {
            if (type.IsAbstract || type.Namespace != "Tl.Generated" || type.Assembly.GetName().Name != "Tl.Generated.Menus.Editor")
                return;
            if (!actual.Add(type.FullName))
                throw new InvalidOperationException("Tl menu probe: duplicate generated type " + type.FullName);
        }
        foreach (var type in TypeCache.GetTypesDerivedFrom<TlMenuTrack>())
            Add(type);
        foreach (var type in TypeCache.GetTypesDerivedFrom<TlMenuMarker>())
            Add(type);
        if (!expected.SetEquals(actual))
            throw new InvalidOperationException("Tl menu probe: missing " + string.Join(", ", expected.Except(actual).OrderBy(name => name, StringComparer.Ordinal))
                + "; unexpected " + string.Join(", ", actual.Except(expected).OrderBy(name => name, StringComparer.Ordinal)));
        RequireIdle();
        Debug.Log("TL-MENU-PROBE ready count=" + actual.Count);
    }
}
