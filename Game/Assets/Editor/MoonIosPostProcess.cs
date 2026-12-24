#if UNITY_IOS
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

// Automatic App Store compliance post-processor for Moonclasp iOS builds:
// - Links AppTrackingTransparency.framework
// - Sets ITSAppUsesNonExemptEncryption = false (smooth TestFlight uploads)
// - Adds NSUserTrackingUsageDescription (Apple ATT requirement for ads)
// - Adds GADApplicationIdentifier (Google test App ID until production ID is configured)
// - Adds Google AdMob's primary SKAdNetworkItems
public static class MoonIosPostProcess
{
    // Replace with your live AdMob iOS App ID when publishing to the App Store.
    const string DefaultAdMobIosAppId = "ca-app-pub-3940256099942544~1458002511";

    static readonly string[] SkAdNetworkIds = {
        "cstr6suwn9.skadnetwork",
        "4fzdc2evr5.skadnetwork",
        "2fnua5tdw4.skadnetwork",
        "ydx93a7ass.skadnetwork",
        "p78axxw29g.skadnetwork",
        "v72qych5uu.skadnetwork",
        "ludvb6z3bs.skadnetwork",
        "cp8zw746q7.skadnetwork",
        "3sh42y64q3.skadnetwork",
        "c6k4g5qg8m.skadnetwork",
        "s39g8k73mm.skadnetwork",
        "3qy4746246.skadnetwork",
        "hs6bdukanm.skadnetwork",
        "mlmmfzh3r3.skadnetwork",
        "v4nxqhlyqp.skadnetwork",
        "wzmmz9fp6w.skadnetwork",
        "su67r6k2v3.skadnetwork",
        "yclnxrl5pm.skadnetwork",
        "7ug5zh24hu.skadnetwork",
        "gta9lk7p23.skadnetwork",
        "vutu7akeur.skadnetwork",
        "y5ghdn5j9k.skadnetwork",
        "v9wttpbfk9.skadnetwork",
        "n38lu8286q.skadnetwork",
        "47vhws6wlr.skadnetwork",
        "kbd757ywx3.skadnetwork",
        "9t245vhmpl.skadnetwork",
        "a2p9lx4jpn.skadnetwork",
        "22mmun2rn5.skadnetwork",
        "4468km3ulz.skadnetwork",
        "2u9pt9hc89.skadnetwork",
        "8s468mfl3y.skadnetwork",
        "ppxm28t8ap.skadnetwork",
        "uw77j35x4d.skadnetwork",
        "pwa73g5rt2.skadnetwork",
        "578prtvx9j.skadnetwork",
        "4dzt52r2t5.skadnetwork",
        "tl55sbb4fm.skadnetwork",
        "e5fvkxwrpn.skadnetwork",
        "8c4e2ghe7u.skadnetwork",
        "3rd42ekr43.skadnetwork",
        "3qcr597p9d.skadnetwork"
    };

    [PostProcessBuild(45)]
    public static void OnPostProcessBuild(BuildTarget target, string buildPath)
    {
        if (target != BuildTarget.iOS) return;

        // 1. Update Info.plist
        string plistPath = Path.Combine(buildPath, "Info.plist");
        var plist = new PlistDocument();
        plist.ReadFromFile(plistPath);
        var root = plist.root;

        root.SetBoolean("ITSAppUsesNonExemptEncryption", false);
        root.SetString("NSUserTrackingUsageDescription",
            "Moonclasp uses this identifier only to deliver more relevant optional rewarded ads. You can play all locks without tracking.");
        root.SetString("GADApplicationIdentifier", DefaultAdMobIosAppId);

        var skArray = root["SKAdNetworkItems"] != null ? root["SKAdNetworkItems"].AsArray() : root.CreateArray("SKAdNetworkItems");
        foreach (string id in SkAdNetworkIds)
        {
            bool exists = false;
            foreach (var elem in skArray.values)
            {
                var d = elem.AsDict();
                if (d != null && d["SKAdNetworkIdentifier"] != null && d["SKAdNetworkIdentifier"].AsString() == id)
                {
                    exists = true;
                    break;
                }
            }
            if (!exists)
            {
                var dict = skArray.AddDict();
                dict.SetString("SKAdNetworkIdentifier", id);
            }
        }
        plist.WriteToFile(plistPath);

        // 2. Link AppTrackingTransparency.framework cleanly
        string projPath = PBXProject.GetPBXProjectPath(buildPath);
        var proj = new PBXProject();
        proj.ReadFromFile(projPath);
        string fwTarget = proj.GetUnityFrameworkTargetGuid();
        if (!string.IsNullOrEmpty(fwTarget))
        {
            proj.AddFrameworkToProject(fwTarget, "AppTrackingTransparency.framework", true);
        }
        proj.WriteToFile(projPath);
    }
}
#endif
