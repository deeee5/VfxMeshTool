using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VfxMeshTool.EditorUI;

public static class VfxDccTargetTest
{
    private const BindingFlags PrivateStatic = BindingFlags.NonPublic | BindingFlags.Static;

    public static void Run()
    {
        var log = new StringBuilder();
        int failures = 0;
        Check("Unsaved scene target survives JSON round-trip", UnsavedTarget);
        Check("Legacy JSON preserves targetInstanceId", LegacySession);

        log.Insert(0, "FAILURES: " + failures + "\n");
        File.WriteAllText(Path.Combine(Application.dataPath, "../dcc_target_test.txt"), log.ToString());
        Debug.Log(log.ToString());
        EditorApplication.Exit(failures == 0 ? 0 : 1);

        void Check(string label, Func<bool> test)
        {
            try
            {
                if (test())
                {
                    log.AppendLine("PASS: " + label);
                    return;
                }
                log.AppendLine("FAIL: " + label);
            }
            catch (Exception ex)
            {
                log.AppendLine("FAIL: " + label + ": " + ex);
            }
            failures++;
        }
    }

    private static bool UnsavedTarget()
    {
        // Single mode replaces the untitled scene without a save prompt; Additive throws while an untitled scene is unsaved.
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        try
        {
            var target = new GameObject("DCC Target Test");
            if (target.scene != scene) SceneManager.MoveGameObjectToScene(target, scene);

            var session = new VfxDccLink.Session();
            var link = typeof(VfxDccLink);
            link.GetMethod("SetTarget", PrivateStatic).Invoke(null, new object[] { session, target });
            // Force the lookup to use the stored ID even if a global ID was generated.
            session.targetGlobalId = "";
            session = JsonUtility.FromJson<VfxDccLink.Session>(JsonUtility.ToJson(session));
            var resolved = (GameObject)link.GetMethod("ResolveTarget", PrivateStatic).Invoke(null, new object[] { session });
            return resolved == target;
        }
        finally
        {
            // The last open scene cannot be closed; start over with another empty one.
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }
    }

    private static bool LegacySession()
    {
        var type = typeof(VfxDccLink).GetNestedType("SessionList", BindingFlags.NonPublic);
        var list = JsonUtility.FromJson("{\"sessions\":[{\"targetInstanceId\":-12345}]}", type);
        var sessions = (List<VfxDccLink.Session>)type.GetField("sessions").GetValue(list);
        return sessions.Count == 1 && sessions[0].targetInstanceId == -12345;
    }
}
