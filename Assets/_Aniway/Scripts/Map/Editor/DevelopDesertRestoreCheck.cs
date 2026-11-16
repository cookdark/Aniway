using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AniWay.Editor
{
    [InitializeOnLoad]
    public static class DevelopDesertRestoreCheck
    {
        private const string ScenePath="Assets/_Aniway/Scenes/Stage01_Lab.unity";
        private const string TempPath="Assets/_Aniway/Scenes/DevelopDesert_CheckOnly.unity";
        private const string Request="Library/DevelopDesertRestore.request";
        private const string Output="C:/workspace/desert-reference-apply/";
        static DevelopDesertRestoreCheck()
        {
            EditorApplication.delayCall+=Run;EditorApplication.projectChanged+=Run;
            EditorApplication.playModeStateChanged+=state=>{if(state==PlayModeStateChange.EnteredEditMode)EditorApplication.delayCall+=Run;};
        }
        private static bool Desert(StageLabRoom room)=>room.name.StartsWith("03_") && room.transform.position.x>=200;

        private static void Run()
        {
            if(!File.Exists(Request))return;
            if(EditorApplication.isPlayingOrWillChangePlaymode){EditorApplication.isPlaying=false;return;}
            File.Delete(Request);
            Scene temporary=default;
            var active=SceneManager.GetActiveScene();
            try
            {
                AssetDatabase.Refresh();
                File.Copy(ScenePath,TempPath,true);
                AssetDatabase.ImportAsset(TempPath,ImportAssetOptions.ForceSynchronousImport);
                temporary=EditorSceneManager.OpenScene(TempPath,OpenSceneMode.Additive);
                var roots=temporary.GetRootGameObjects();
                var sourceRooms=roots.SelectMany(o=>o.GetComponentsInChildren<StageLabRoom>(true)).Where(Desert).ToArray();
                if(sourceRooms.Length!=4 || roots.Any(o=>o.name=="Desert_Canyon_Concept"))throw new InvalidOperationException("Desert reference background was not removed.");
                var generators=sourceRooms.SelectMany(r=>r.GetComponentsInChildren<DesertRoomTiles>(true)).ToArray();
                foreach(var generator in generators)generator.enabled=false;
                var target=SceneManager.GetSceneByPath(ScenePath);
                int visibleLive=0;
                if(!target.IsValid() || !target.isLoaded)throw new InvalidOperationException("Open Stage01_Lab before applying the restored desert.");
                if(target.IsValid() && target.isLoaded)
                {
                    var liveRooms=target.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<StageLabRoom>(true)).Where(Desert).ToArray();
                    foreach(var generator in liveRooms.SelectMany(r=>r.GetComponentsInChildren<DesertRoomTiles>(true)))generator.enabled=false;
                    foreach(var obsolete in target.GetRootGameObjects().Where(o=>o.name=="Desert_Canyon_Concept"))Undo.DestroyObjectImmediate(obsolete);
                    var sprites=new Dictionary<SpriteRenderer,Sprite>();
                    foreach(var source in sourceRooms)
                    {
                        var live=liveRooms.Single(r=>r.name==source.name);
                        Sync(source.transform,live.transform,sprites);
                        foreach(string field in new[]{"_floorSize","_wallPadding"})
                        {
                            var from=new SerializedObject(source);var to=new SerializedObject(live);
                            to.FindProperty(field).vector2Value=from.FindProperty(field).vector2Value;to.ApplyModifiedPropertiesWithoutUndo();
                        }
                    }
                    foreach(var generator in liveRooms.SelectMany(r=>r.GetComponentsInChildren<DesertRoomTiles>(true)))generator.enabled=true;
                    var runtime=sprites.Keys.ToDictionary(r=>r,r=>r.sprite);
                    try
                    {
                        foreach(var pair in sprites)pair.Key.sprite=pair.Value;
                        EditorSceneManager.MarkSceneDirty(target);
                        if(!EditorSceneManager.SaveScene(target))throw new IOException("Restored map could not be saved.");
                    }
                    finally{foreach(var pair in runtime)if(pair.Key!=null)pair.Key.sprite=pair.Value;}
                    visibleLive=liveRooms.SelectMany(r=>r.GetComponentsInChildren<SpriteRenderer>())
                        .Count(r=>r.enabled && r.sprite!=null && r.name.StartsWith("Desert_") && r.GetComponent<PolygonCollider2D>()!=null);
                    if(visibleLive!=12)throw new InvalidOperationException("Expected 12 visible solid obstacles in the OPEN scene, found "+visibleLive);
                }
                foreach(var generator in generators)generator.enabled=true;
                foreach(var exit in roots.SelectMany(o=>o.GetComponentsInChildren<StageLabExit>(true)))exit.SetOpen(true);
                foreach(var root in roots)
                    foreach(var t in root.GetComponentsInChildren<Transform>(true))t.gameObject.layer=31;
                Physics2D.SyncTransforms();
                foreach(float edge in new[]{220f,245f,270f})
                {
                    var hits=Physics2D.CircleCastAll(new Vector2(edge-.5f,.5f),.32f,Vector2.right,2f,1<<31);
                    if(hits.Any(h=>!h.collider.isTrigger))throw new InvalidOperationException("Restored open corridor blocked at "+edge+": "+string.Join(",",hits.Where(h=>!h.collider.isTrigger).Select(h=>h.collider.name)));
                }
                int solid=0;
                foreach(var room in sourceRooms)
                    foreach(var renderer in room.GetComponentsInChildren<SpriteRenderer>().Where(r=>r.enabled && r.name.StartsWith("Desert_") && !r.name.Contains("Thorns")))
                    {
                        var collider=renderer.GetComponent<PolygonCollider2D>();
                        if(collider==null)continue;
                        if(collider.pathCount==0 || collider.GetPath(0).Length<3 || collider.isTrigger)throw new InvalidOperationException("Empty solid terrain: "+renderer.name);
                        if(renderer.sortingOrder>=-1)throw new InvalidOperationException("Terrain draws over actors: "+renderer.name);
                        solid++;
                    }
                if(solid<8)throw new InvalidOperationException("Missing restored rock/fossil collision.");
                int pools=0;
                foreach(var pool in roots.SelectMany(o=>o.GetComponentsInChildren<SpriteRenderer>(true)).Where(r=>r.name=="Swamp_LilyPool" && r.gameObject.activeInHierarchy))
                {
                    var collider=pool.GetComponent<PolygonCollider2D>();
                    if(collider==null || collider.pathCount==0 || collider.isTrigger || !collider.enabled)throw new InvalidOperationException("Swamp water is walkable.");
                    pools++;
                }
                foreach(var room in roots.SelectMany(o=>o.GetComponentsInChildren<StageLabRoom>(true)).Where(r=>r.transform.position.x<200))room.gameObject.SetActive(false);
                foreach(var canvas in roots.SelectMany(o=>o.GetComponentsInChildren<Canvas>(true)))canvas.enabled=false;
                var camera=roots.SelectMany(o=>o.GetComponentsInChildren<Camera>(true)).First(c=>c.CompareTag("MainCamera"));
                camera.cullingMask=1<<31;camera.transform.position=new Vector3(249.5f,0,-10);camera.orthographicSize=17;
                var rt=new RenderTexture(2700,918,24);var previous=RenderTexture.active;
                try
                {
                    camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;
                    var image=new Texture2D(2700,918,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,2700,918),0,0);image.Apply();
                    File.WriteAllBytes(Output+"develop-desert-restored.png",image.EncodeToPNG());UnityEngine.Object.DestroyImmediate(image);
                }
                finally{camera.targetTexture=null;RenderTexture.active=previous;rt.Release();UnityEngine.Object.DestroyImmediate(rt);}
                File.WriteAllText(Output+"rollback-check.txt","PASS: develop desert art/layout restored; "+visibleLive+" visible solid obstacles in OPEN scene; reference background absent; three original corridors clear; "+solid+" solid terrain objects below actors; "+pools+" solid swamp pools.");
            }
            catch(Exception e){File.WriteAllText(Output+"rollback-check.txt",e.ToString());Debug.LogException(e);}
            finally
            {
                if(temporary.IsValid() && temporary.isLoaded)EditorSceneManager.CloseScene(temporary,true);
                if(active.IsValid() && active.isLoaded)SceneManager.SetActiveScene(active);
                AssetDatabase.DeleteAsset(TempPath);
            }
        }

        private static void Sync(Transform source,Transform target,Dictionary<SpriteRenderer,Sprite> sprites)
        {
            target.gameObject.SetActive(source.gameObject.activeSelf);target.gameObject.layer=source.gameObject.layer;
            target.localPosition=source.localPosition;target.localRotation=source.localRotation;target.localScale=source.localScale;
            var sr=source.GetComponent<SpriteRenderer>();var dr=target.GetComponent<SpriteRenderer>();
            if(sr!=null && dr!=null)
            {
                dr.enabled=sr.enabled;dr.sprite=sr.sprite;dr.color=sr.color;dr.sortingLayerID=sr.sortingLayerID;dr.sortingOrder=sr.sortingOrder;
                dr.drawMode=sr.drawMode;dr.size=sr.size;dr.flipX=sr.flipX;dr.flipY=sr.flipY;dr.sharedMaterials=sr.sharedMaterials;sprites[dr]=sr.sprite;
            }
            foreach(var sc in source.GetComponents<Collider2D>())
            {
                var dc=target.GetComponent(sc.GetType()) as Collider2D;
                if(dc==null)dc=(Collider2D)Undo.AddComponent(target.gameObject,sc.GetType());
                dc.enabled=sc.enabled;dc.isTrigger=sc.isTrigger;dc.offset=sc.offset;
                if(sc is BoxCollider2D sb && dc is BoxCollider2D db)db.size=sb.size;
                if(sc is PolygonCollider2D sp && dc is PolygonCollider2D dp)
                {dp.pathCount=sp.pathCount;for(int i=0;i<sp.pathCount;i++)dp.SetPath(i,sp.GetPath(i));}
            }
            var sg=source.GetComponent<DesertRoomTiles>();var dg=target.GetComponent<DesertRoomTiles>();
            if(sg!=null && dg!=null)
            {
                var a=new SerializedObject(sg);var b=new SerializedObject(dg);
                foreach(string field in new[]{"_source","_floorSource","_props","_material"})b.FindProperty(field).objectReferenceValue=a.FindProperty(field).objectReferenceValue;
                b.FindProperty("_size").vector2IntValue=a.FindProperty("_size").vector2IntValue;b.ApplyModifiedPropertiesWithoutUndo();
            }
            var sn=source.GetComponent<NavGrid>();var dn=target.GetComponent<NavGrid>();
            if(sn!=null && dn!=null){var a=new SerializedObject(sn);var b=new SerializedObject(dn);b.FindProperty("_size").vector2Value=a.FindProperty("_size").vector2Value;b.ApplyModifiedPropertiesWithoutUndo();}
            var se=source.GetComponent<StageLabExit>();var de=target.GetComponent<StageLabExit>();
            if(se!=null && de!=null){var a=new SerializedObject(se);var b=new SerializedObject(de);b.FindProperty("_hideOpenMarker").boolValue=a.FindProperty("_hideOpenMarker").boolValue;b.ApplyModifiedPropertiesWithoutUndo();}
            var used=new HashSet<Transform>();
            foreach(Transform child in source)
            {
                var match=target.Cast<Transform>().FirstOrDefault(t=>!used.Contains(t) && t.name==child.name);
                if(match==null)throw new InvalidOperationException("Missing original desert child "+child.name);
                used.Add(match);Sync(child,match,sprites);
            }
        }
    }
}
