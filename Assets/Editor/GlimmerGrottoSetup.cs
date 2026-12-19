using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.InputSystem;

public static class GlimmerGrottoSetup {
 static T Ensure<T>(GameObject g) where T : Component {
  T component = g.GetComponent<T>();
  if (component == null) component = Undo.AddComponent<T>(g);
  if (component == null) throw new InvalidOperationException("Cannot add " + typeof(T).Name + " to " + g.name);
  return component;
 }
 static void Folder(string p) { if (!AssetDatabase.IsValidFolder(p)) AssetDatabase.CreateFolder("Assets",p.Substring(7)); }
 static T Asset<T>(string p, Func<T> create) where T:UnityEngine.Object { var a=AssetDatabase.LoadAssetAtPath<T>(p); if(a) return a; a=create(); AssetDatabase.CreateAsset(a,p); return a; }
 static Sprite[] Sprites(string token) => AssetDatabase.FindAssets("t:Texture2D",new[]{"Assets"}).Select(AssetDatabase.GUIDToAssetPath).Where(p=>p.IndexOf(token,StringComparison.OrdinalIgnoreCase)>=0).SelectMany(AssetDatabase.LoadAllAssetsAtPath).OfType<Sprite>().OrderBy(s=>s.name, ComparerByNaturalName.Instance).ToArray();
 sealed class ComparerByNaturalName : System.Collections.Generic.IComparer<string> {
  public static readonly ComparerByNaturalName Instance = new ComparerByNaturalName();
  public int Compare(string a,string b) => EditorUtility.NaturalCompare(a,b);
 }
 static Sprite Import(string name,float ppu,FilterMode filter) { var p="Assets/Sprites/"+name+".png"; var i=AssetImporter.GetAtPath(p) as TextureImporter; if(!i) throw new Exception("Missing "+p); i.textureType=TextureImporterType.Sprite; i.spriteImportMode=SpriteImportMode.Single; i.spritePixelsPerUnit=ppu; i.filterMode=filter; i.SaveAndReimport(); return AssetDatabase.LoadAssetAtPath<Sprite>(p); }
 static int Layer(string n)=>LayerMask.NameToLayer(n);
 static void Layers() {
  var so=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]); var l=so.FindProperty("layers"); string[] names={"Ground","Climbing","Player","Background","Bouncing","Enemy","Hazards","Bullet"};
  foreach(var n in names) { if(Layer(n)>=0) continue; int preferred=6+Array.IndexOf(names,n); int idx=Enumerable.Range(8,24).FirstOrDefault(k=>string.IsNullOrEmpty(l.GetArrayElementAtIndex(k).stringValue)); if(string.IsNullOrEmpty(l.GetArrayElementAtIndex(preferred).stringValue)) idx=preferred; if(idx==0) throw new Exception("No free layer"); l.GetArrayElementAtIndex(idx).stringValue=n; }
  var tags=so.FindProperty("tags"); if(!Enumerable.Range(0,tags.arraySize).Any(i=>tags.GetArrayElementAtIndex(i).stringValue=="Enemy")){tags.InsertArrayElementAtIndex(tags.arraySize);tags.GetArrayElementAtIndex(tags.arraySize-1).stringValue="Enemy";}
  var s=so.FindProperty("m_SortingLayers"); foreach(var n in new[]{"Hazards","Enemy"}) { if(Enumerable.Range(0,s.arraySize).Any(i=>s.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue==n)) continue; int idx=Enumerable.Range(0,s.arraySize).FirstOrDefault(i=>s.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue=="Player"); if(idx==0) idx=s.arraySize; s.InsertArrayElementAtIndex(idx); var e=s.GetArrayElementAtIndex(idx);e.FindPropertyRelative("name").stringValue=n;e.FindPropertyRelative("uniqueID").longValue=n=="Enemy"?183726541:183726542; }
  so.ApplyModifiedProperties(); AssetDatabase.SaveAssets();
  for(int i=0;i<32;i++){ Physics2D.IgnoreLayerCollision(Layer("Background"),i,true); Physics2D.IgnoreLayerCollision(Layer("Enemy"),i, !new[]{Layer("Ground"),Layer("Player"),Layer("Enemy"),Layer("Bullet")}.Contains(i)); Physics2D.IgnoreLayerCollision(Layer("Bullet"),i,!new[]{Layer("Ground"),Layer("Enemy")}.Contains(i)); } Physics2D.IgnoreLayerCollision(Layer("Hazards"),Layer("Enemy"),true);
 }
 static Tilemap Map(Transform grid,string name,string layer,string sorting,bool trigger,PhysicsMaterial2D mat=null){var t=grid.Find(name); var g=t?t.gameObject:new GameObject(name); if(!t){Undo.RegisterCreatedObjectUndo(g,"Create tilemap");g.transform.SetParent(grid,false);} g.layer=Layer(layer);var m=Ensure<Tilemap>(g);Ensure<TilemapRenderer>(g).sortingLayerName=sorting;var c=Ensure<TilemapCollider2D>(g);c.isTrigger=trigger;c.sharedMaterial=mat;Ensure<Rigidbody2D>(g).bodyType=RigidbodyType2D.Static;return m;}
 static AnimationClip Clip(string name,Sprite[] frames,bool loop){var a=Asset("Assets/Animations/"+name+".anim",()=>new AnimationClip());a.frameRate=10;AnimationUtility.SetObjectReferenceCurve(a,EditorCurveBinding.PPtrCurve("",typeof(SpriteRenderer),"m_Sprite"),frames.Select((s,i)=>new ObjectReferenceKeyframe{time=i/10f,value=s}).ToArray());var settings=AnimationUtility.GetAnimationClipSettings(a);settings.loopTime=loop;AnimationUtility.SetAnimationClipSettings(a,settings);EditorUtility.SetDirty(a);return a;}
 static void Field(Component c,string n,UnityEngine.Object v){var s=new SerializedObject(c);var p=s.FindProperty(n);if(p==null)throw new Exception("Missing field "+n);p.objectReferenceValue=v;s.ApplyModifiedProperties();}
 static void Player(GameObject p,GameObject bullet,PhysicsMaterial2D slippery){var cap=p.GetComponent<CapsuleCollider2D>();cap.sharedMaterial=slippery;var feet=Ensure<BoxCollider2D>(p);feet.size=new Vector2(cap.size.x*.65f,.12f);feet.offset=new Vector2(cap.offset.x,cap.offset.y-cap.size.y/2+.06f);feet.sharedMaterial=slippery;var rb=p.GetComponent<Rigidbody2D>();rb.gravityScale=8;rb.collisionDetectionMode=CollisionDetectionMode2D.Continuous;rb.freezeRotation=true;p.layer=Layer("Player");var gun=p.transform.Find("Gun");if(!gun){gun=new GameObject("Gun").transform;gun.SetParent(p.transform,false);gun.localPosition=new Vector3(.55f,0,0);}var pm=p.GetComponent<PlayerMovement>();Field(pm,"bullet",bullet);Field(pm,"gun",gun);}
 [MenuItem("Tools/Glimmer Grotto/Setup LG5 & LG6")]
 public static void Setup(){if(EditorApplication.isPlaying)return;try{
 var p=GameObject.Find("Kaan (Player)");var grid=GameObject.Find("Tilemaps");if(!p||!grid||!p.GetComponent<PlayerMovement>()||!p.GetComponent<CapsuleCollider2D>())throw new Exception("Open SampleScene with Kaan (Player) and Tilemaps first.");
 var enemy=Sprites("SPA_Enemy_Right_Red");
 var bronze=Sprites("SPA_Player_Bronze");
 var dying=bronze.FirstOrDefault(s=>s.name.EndsWith("_12",StringComparison.OrdinalIgnoreCase));
 var spikes=Sprites("Spikes.png").FirstOrDefault();
 if(enemy.Length==0 || !dying || !spikes) throw new Exception("Sprite check failed. Red enemy frames: "+enemy.Length+"; bronze frames: "+string.Join(", ",bronze.Select(s=>s.name))+"; spikes: "+(spikes?spikes.name:"missing"));
 var ac=p.GetComponent<Animator>().runtimeAnimatorController as AnimatorController;if(!ac)throw new Exception("Player Animator Controller missing");
 if(!EditorUtility.DisplayDialog("LG5 + LG6","Save a backup first. This modifies the current scene, player prefab and project settings.","Setup","Cancel"))return;
 foreach(var f in new[]{"Assets/Animations","Assets/Materials","Assets/Tiles","Assets/Prefabs"})Folder(f);var mushroom=Import("mushroom",32,FilterMode.Point);var star=Import("star",100,FilterMode.Bilinear);Layers();
 var slippery=Asset("Assets/Materials/Slippery.physicsMaterial2D",()=>new PhysicsMaterial2D());slippery.friction=0;slippery.bounciness=0;var bouncy=Asset("Assets/Materials/Bouncy.physicsMaterial2D",()=>new PhysicsMaterial2D());bouncy.friction=.4f;bouncy.bounciness=1.2f;EditorUtility.SetDirty(slippery);EditorUtility.SetDirty(bouncy);
 var bounce=Map(grid.transform,"Bouncing","Bouncing","Platforms",false,bouncy);var hazard=Map(grid.transform,"Hazards","Hazards","Hazards",false);Map(grid.transform,"Water","Hazards","Water",true);
 var mt=Asset("Assets/Tiles/Mushroom.asset",()=>ScriptableObject.CreateInstance<Tile>());mt.sprite=mushroom;mt.colliderType=Tile.ColliderType.Sprite;EditorUtility.SetDirty(mt);var st=Asset("Assets/Tiles/Spikes.asset",()=>ScriptableObject.CreateInstance<Tile>());st.sprite=spikes;st.colliderType=Tile.ColliderType.Sprite;EditorUtility.SetDirty(st);
 var bg=new GameObject("Bullet");bg.layer=Layer("Bullet");var sr=bg.AddComponent<SpriteRenderer>();sr.sprite=star;sr.sortingLayerName="Player";sr.sortingOrder=-1;var rb=bg.AddComponent<Rigidbody2D>();rb.gravityScale=0;rb.collisionDetectionMode=CollisionDetectionMode2D.Continuous;bg.AddComponent<CircleCollider2D>().radius=.2f;bg.AddComponent<Bullet>();var bullet=PrefabUtility.SaveAsPrefabAsset(bg,"Assets/Prefabs/Bullet.prefab");UnityEngine.Object.DestroyImmediate(bg);
 var dc=Clip("Dying",new[]{dying},false);if(!ac.parameters.Any(x=>x.name=="dying"))ac.AddParameter("dying",AnimatorControllerParameterType.Trigger);var sm=ac.layers[0].stateMachine;var ds=sm.states.Select(x=>x.state).FirstOrDefault(x=>x.name=="Dying")??sm.AddState("Dying");ds.motion=dc;if(!sm.anyStateTransitions.Any(x=>x.destinationState==ds)){var tr=sm.AddAnyStateTransition(ds);tr.hasExitTime=false;tr.duration=0;tr.canTransitionToSelf=false;tr.AddCondition(AnimatorConditionMode.If,0,"dying");}
 var prefab=PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(p);if(!string.IsNullOrEmpty(prefab)){var root=PrefabUtility.LoadPrefabContents(prefab);try{Player(root,bullet,slippery);PrefabUtility.SaveAsPrefabAsset(root,prefab);}finally{PrefabUtility.UnloadPrefabContents(root);}}Player(p,bullet,slippery);
 var e=GameObject.Find("Gloop (Enemy)");if(!e){e=new GameObject("Gloop (Enemy)");Undo.RegisterCreatedObjectUndo(e,"Gloop");e.transform.position=p.transform.position+Vector3.right*5;}e.layer=Layer("Enemy");e.tag="Enemy";var es=Ensure<SpriteRenderer>(e);es.sprite=enemy[0];es.sortingLayerName="Enemy";var er=Ensure<Rigidbody2D>(e);er.bodyType=RigidbodyType2D.Kinematic;var ec=Ensure<CapsuleCollider2D>(e);ec.direction=CapsuleDirection2D.Horizontal;ec.size=new Vector2(.65f,.4f);ec.offset=new Vector2(0,-.2f);var sensor=Ensure<BoxCollider2D>(e);sensor.isTrigger=true;sensor.size=new Vector2(.12f,.4f);sensor.offset=new Vector2(.3f,-.4f);Ensure<EnemyMovement>(e);var clip=Clip("Gloop",enemy,true);var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Animations/Gloop.controller");if(!controller){controller=AnimatorController.CreateAnimatorControllerAtPath("Assets/Animations/Gloop.controller");controller.AddMotion(clip);}Ensure<Animator>(e).runtimeAnimatorController=controller;
 EditorUtility.SetDirty(ac);EditorSceneManager.MarkSceneDirty(p.scene);AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(p.scene);Selection.activeGameObject=e;Debug.Log("LG5/LG6 setup finished. Place Gloop on ground, paint Mushroom and Spikes tiles, verify Attack binding and test.");
 }catch(Exception ex){Debug.LogException(ex);}}
}
