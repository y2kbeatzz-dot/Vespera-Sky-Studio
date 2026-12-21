using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace Ksyusha.Vespera
{
 public sealed class VesperaStudio : EditorWindow
 {
  const string Sky="Vespera/Celestial Sky";
  const string Root="Assets/Vespera Outputs";
  const string CustomRoot="Assets/Vespera/Custom Themes";
  const string PresetRoot=CustomRoot+"/Presets";
  static readonly string[] Names={"Gothic Cathedral","Blood Moon","Fallen Angel","Eternal Darkness","Purple Abyss","Cherry Blossom","Heavenly Gates","Cyberpunk City","999 Forever","Rainy Night","Christmas Wonderland","Liminal Dreams","Crimson Eclipse","Midnight Lavender","Black Rose","Frozen Moon","Emerald Aurora","Peach Sunrise","Ocean Twilight","Neon Tokyo","Ghost Realm","Solar Flare","Pastel Dream","Voidwalker","Silver Rain","Winter Solstice","Rose Gold","Blue Hour","Amethyst Storm","Angel Dust","Obsidian","Candy Cosmos"};
  static readonly string[] Colors={
   "110c24 835c97 080713 eedcff","14030c ba203c 0c0208 ff512f","181627 e8a999 201827 fff1d6",
   "03040c 28314e 030409 b0c3ff","130832 a55df2 100922 e6ccff","806ab2 ffbed4 5f3453 fff6e5",
   "488edf ffe7ba 9389bb fff5d0","150d40 ff297c 100a26 42faff","1c0845 f48744 180d35 ffe8b4",
   "091223 476485 050916 bfdbf9","052238 61c6b0 0e2339 fff5d6","4a4175 ffaf88 382b57 fff3e4","19020b 9f0a24 090105 ff341b","110b2e 9572cf 160d30 e9d5ff","10050e 8d315e 080409 ffa4c8","071c36 71c6eb 10243a d8f9ff","031c24 26cda0 071d2c b8ffe8","6962a4 ffb38a 654c73 fff1bc","071e45 3a9cbd 061a30 c8f4ff","180a39 f32b9e 07152d 46efff","172027 9aaeb3 10181c e6ffff","3c0b12 ff7b19 23080b fff1a0","8d8ac8 ffc7e7 8277ad fff6df","020208 24114d 030207 b58aff","15202e 687e99 0b111b d5e4ff","09152b 8ca6cc 152235 fff4d5","53314d e9a185 41273e ffe3ba","09183d 526fba 0b1730 c7d8ff","190d36 7945ae 12091e e1c0ff","53638e e7d6ef 64617f fff9e7","030305 34333e 050506 e1dce9","40225e ff82bf 30205c b8f9ff"};
  [SerializeField] int mode,theme=4;
  [SerializeField] bool paused,lighting,fog,lite=true;
  [SerializeField] float density=.012f,angle,pitch=12,clock;
  [SerializeField] Vector2 scroll;
  [NonSerialized] Material sky;
  Camera cam;
  Skybox backdrop;
  RenderTexture rt;
  double last;
  Material source;
  [SerializeField] string customThemeGuid="";
  bool refreshThemes=true;
  string[] customNames=new string[0];
  string[] customPaths=new string[0];
  [MenuItem("Vespera/Avatar Project")]
  static void OpenAvatar(){Open();GetWindow<VesperaStudio>().mode=3;}
  [MenuItem("Vespera/Sky Studio")]
  [MenuItem("Tools/Vespera/Sky Studio")]
  static void Open(){
   var w=GetWindow<VesperaStudio>("Vespera");
   w.minSize=new Vector2(354,500);
   w.Show();
  }
  [MenuItem("Vespera/Check installation")]
  static void Check(){
   Shader sh=Shader.Find(Sky);
   string result="Vespera shader missing. Reimport both files.";
   if(sh){
    if(GraphicsSettings.currentRenderPipeline!=null) result="Use a Built-in Render Pipeline project.";
    else if(!sh.isSupported||ShaderUtil.ShaderHasError(sh)) result="Shader errors or unsupported graphics device. Check the Console.";
    else if(!Shader.Find("Skybox/Panoramic")) result="Unity panoramic shader missing. Static export unavailable.";
    else result="Both shaders found. No reported shader errors on this editor device. Test your target platform separately.";
   }
   EditorUtility.DisplayDialog("Vespera  /  Installation",result,"OK");
  }
  static void EnsureFolder(string path){
   var parts=path.Split('/');
   var parent=parts[0];
   for(int i=1;i<parts.Length;i++){
    string current=parent+"/"+parts[i];
    if(!AssetDatabase.IsValidFolder(current)) AssetDatabase.CreateFolder(parent,parts[i]);
    parent=current;
   }
  }
  void RefreshCustomThemes(){
   refreshThemes=false;
   var guids=AssetDatabase.IsValidFolder(PresetRoot)?AssetDatabase.FindAssets("t:Material",new[]{PresetRoot}):Array.Empty<string>();
   var paths=new System.Collections.Generic.List<string>();
   foreach(string guid in guids){
    string path=AssetDatabase.GUIDToAssetPath(guid);
    var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
    if(mat && mat.shader && mat.shader.name==Sky) paths.Add(path);
   }
   paths.Sort(StringComparer.OrdinalIgnoreCase);
   customPaths=paths.ToArray();
   customNames=new string[customPaths.Length];
   for(int i=0;i<customPaths.Length;i++) customNames[i]=Path.GetFileNameWithoutExtension(customPaths[i]);
  }
  string ActiveCustomPath(){
   string path=AssetDatabase.GUIDToAssetPath(customThemeGuid);
   if(string.IsNullOrEmpty(path)||!path.StartsWith(PresetRoot+"/",StringComparison.Ordinal)) return null;
   var existing=AssetDatabase.LoadAssetAtPath<Material>(path);
   if(!existing||!existing.shader||existing.shader.name!=Sky) return null;
   return path;
  }
  void SaveCustom(string path){
   EnsureFolder(PresetRoot);
   var existing=AssetDatabase.LoadAssetAtPath<Material>(path);
   if(existing&&(!existing.shader||existing.shader.name!=Sky)){EditorUtility.DisplayDialog("Vespera","Choose a Vespera material or a new filename.","OK");return;}
   if(existing){
    Undo.RecordObject(existing,"Update Vespera custom theme");
    existing.CopyPropertiesFromMaterial(sky);
    existing.SetFloat("_Bake",0);existing.SetFloat("_Clock",-1);
    EditorUtility.SetDirty(existing);
   }else{
    var saved=new Material(sky){hideFlags=HideFlags.None};
    saved.SetFloat("_Bake",0);saved.SetFloat("_Clock",-1);
    AssetDatabase.CreateAsset(saved,path);
   }
   AssetDatabase.SaveAssets();
   customThemeGuid=AssetDatabase.AssetPathToGUID(path);
   source=AssetDatabase.LoadAssetAtPath<Material>(path);
   RefreshCustomThemes();
  }
  void SaveCustomAs(){
   EnsureFolder(PresetRoot);
   string path=EditorUtility.SaveFilePanelInProject("Save Vespera custom theme",Names[theme],"mat","This preset is saved outside the installed VPM package.",PresetRoot);
   if(string.IsNullOrEmpty(path)) return;
   if(!path.StartsWith(PresetRoot+"/",StringComparison.Ordinal)){
    EditorUtility.DisplayDialog("Vespera","Choose a location in "+PresetRoot+" to protect your themes during package updates.","OK");return;
   }
   if(AssetDatabase.LoadMainAssetAtPath(path)!=null&&!EditorUtility.DisplayDialog("Replace saved theme?","Overwrite "+Path.GetFileName(path)+"?","Replace","Cancel"))return;
   SaveCustom(path);
  }
  void CustomThemesUI(){
   Header("04    /    My custom themes");
   EditorGUILayout.HelpBox("Saved in "+PresetRoot+" — preserved when Vespera updates. Your avatar's automatic sky settings still do not require saving the scene.",MessageType.None);
   if(refreshThemes) RefreshCustomThemes();
   int current=Array.IndexOf(customPaths,ActiveCustomPath());
   string[] options=new string[customNames.Length+1];options[0]="Select a saved theme…";
   Array.Copy(customNames,0,options,1,customNames.Length);
   int selected=EditorGUILayout.Popup("Saved themes",current+1,options);
   if(selected>0 && selected-1!=current){
    string path=customPaths[selected-1];var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
    if(mat){sky.CopyPropertiesFromMaterial(mat);Set("Bake",0);customThemeGuid=AssetDatabase.AssetPathToGUID(path);source=mat;AvatarSync();}
   }
   EditorGUILayout.BeginHorizontal();
   if(GUILayout.Button("Save as new…")) SaveCustomAs();
   using(new EditorGUI.DisabledScope(string.IsNullOrEmpty(ActiveCustomPath()))){
    if(GUILayout.Button("Save changes")) SaveCustom(ActiveCustomPath());
    if(GUILayout.Button("Duplicate")){
     string old=ActiveCustomPath();string next=AssetDatabase.GenerateUniqueAssetPath(PresetRoot+"/"+Path.GetFileNameWithoutExtension(old)+" Copy.mat");SaveCustom(next);
    }
   }
   EditorGUILayout.EndHorizontal();
   EditorGUILayout.BeginHorizontal();
   using(new EditorGUI.DisabledScope(string.IsNullOrEmpty(ActiveCustomPath()))){
    if(GUILayout.Button("Rename")){
     string old=ActiveCustomPath();string name=EditorUtility.SaveFilePanelInProject("Rename Vespera theme",Path.GetFileNameWithoutExtension(old),"mat","Choose a new theme name in the same folder.",PresetRoot);
     if(!string.IsNullOrEmpty(name) && name.StartsWith(PresetRoot+"/",StringComparison.Ordinal) && name!=old && !AssetDatabase.LoadAssetAtPath<Material>(name)){
      string error=AssetDatabase.MoveAsset(old,name);
      if(!string.IsNullOrEmpty(error)) EditorUtility.DisplayDialog("Rename failed",error,"OK");
      else {customThemeGuid=AssetDatabase.AssetPathToGUID(name);RefreshCustomThemes();}
     }
    }
    if(GUILayout.Button("Delete")){
     string old=ActiveCustomPath();
     if(EditorUtility.DisplayDialog("Delete custom sky?","Permanently delete "+Path.GetFileName(old)+"?","Delete","Cancel")){
      AssetDatabase.DeleteAsset(old);customThemeGuid="";source=null;RefreshCustomThemes();
     }
    }
   }
   if(GUILayout.Button("Open themes folder")){EnsureFolder(PresetRoot);EditorUtility.RevealInFinder(Path.GetFullPath(PresetRoot));}
   EditorGUILayout.EndHorizontal();
   Header("05    /    Material tools");
  }
  void AvatarSync(){if(mode==3&&AvatarSky.Enabled) AvatarSky.Store(sky);}
  static Color Hex(string h){ ColorUtility.TryParseHtmlString("#"+h,out var color); return color; }
  void Set(string k,float v)=>sky.SetFloat("_"+k,v);
  void Preset(int n){
   theme=n;
   if(sky) DestroyImmediate(sky);
   sky=new Material(Shader.Find(Sky)){hideFlags=HideFlags.HideAndDontSave};
   var p=Colors[n].Split(' ');
   for(int j=0;j<4;j++) sky.SetColor(new[]{"_Zenith","_Rim","_Floor","_LightTint"}[j],Hex(p[j]));
   if(n>=12){
    float[,] values={{0.24f,0.38f,0.2f,1f,0f,0f,0f},{0.12f,0.3f,0.7f,1.5f,0f,0f,1f},{0.15f,0.6f,0.3f,0.8f,0f,0f,0f},{0.17f,0.45f,0.25f,1f,0.9f,0f,0f},{0.08f,0.8f,0.85f,1.5f,0f,0f,0.3f},{0.12f,0.65f,0f,0f,0f,0f,0f},{0.13f,0.5f,0.4f,0.7f,0f,0f,0f},{0.16f,0.4f,0.4f,0.8f,0f,0.65f,0f},{0.2f,0.9f,0.05f,0.15f,0f,0f,0f},{0.3f,0.25f,0.2f,0.1f,0f,0f,0f},{0.1f,0.55f,0f,0.15f,0f,0f,0f},{0.06f,0.08f,1f,1.8f,0f,0f,1f},{0.09f,1f,0f,0.1f,0f,1f,0f},{0.2f,0.6f,0.3f,1f,1f,0f,0f},{0.14f,0.55f,0.1f,0.1f,0f,0f,0f},{0.1f,0.4f,0.45f,1.2f,0f,0f,0f},{0.15f,1f,0.4f,0.5f,0f,0.85f,0f},{0.15f,0.8f,0.15f,0.3f,0.3f,0f,0f},{0.18f,0.2f,0f,0.3f,0f,0f,0f},{0.12f,0.4f,1f,1.5f,0f,0f,0.8f}};
    string[] keys={"Moon","Clouds","Galaxy","Stars","Snow","Rain","Meteor"};
    for(int i=0;i<keys.Length;i++) Set(keys[i],values[n-12,i]);
   }else{
   Set("Moon",new float[]{.08f,.21f,.11f,0,.075f,.12f,.15f,.19f,.13f,.05f,.1f,.16f}[n]);
   Set("Clouds",new float[]{.78f,.52f,.63f,.1f,.24f,.54f,.8f,.25f,.4f,1,.5f,.65f}[n]);
   Set("Galaxy",n==4||n==8?1:n==6||n==9?0:.32f);
   Set("Stars",n==6||n==5?0:n==9?.15f:1.2f);
   Set("Snow",n==10?.95f:n==5?.32f:0);
   Set("Rain",n==9?.86f:n==7?.35f:0);
   Set("Meteor",n==4||n==8?1:0);
   }
   source=null;customThemeGuid="";
   clock=0;
  }
  void OnEnable(){
   refreshThemes=true;
   EditorApplication.projectChanged+=ProjectChanged;
   EditorApplication.playModeStateChanged+=PlayChange;
   UnityEditor.SceneManagement.EditorSceneManager.activeSceneChangedInEditMode+=ChangeScene;
  }
  void ProjectChanged(){refreshThemes=true;Repaint();}
  void ChangeScene(Scene a,Scene b){ReleaseView();}
  void PlayChange(PlayModeStateChange state){
   if(state==PlayModeStateChange.ExitingEditMode) ReleaseView();
  }
  void OnDisable(){
   EditorApplication.projectChanged-=ProjectChanged;
   EditorApplication.playModeStateChanged-=PlayChange;
   UnityEditor.SceneManagement.EditorSceneManager.activeSceneChangedInEditMode-=ChangeScene;
   ReleaseView();
   if(sky) DestroyImmediate(sky);
  }
  void ReleaseView(){
   if(cam) DestroyImmediate(cam.gameObject);
   if(rt) DestroyImmediate(rt);
  }
  void Update(){
   double now=EditorApplication.timeSinceStartup;
   if(now-last<.083) return;
   if(!paused) clock+=(float)Math.Min(.2,now-last);
   last=now;
   if(mode!=3&&(!paused||mode==1)) Repaint();
  }
  void Render(int width,int height){
   if(!cam){
    var go=new GameObject("Vespera preview"){hideFlags=HideFlags.HideAndDontSave};
    cam=go.AddComponent<Camera>();
    cam.enabled=false;
    cam.cameraType=CameraType.Preview;
    cam.stereoTargetEye=StereoTargetEyeMask.None;
    backdrop=go.AddComponent<Skybox>();
   }
   if(!rt||rt.width!=width||rt.height!=height){
    if(rt) DestroyImmediate(rt);
    rt=new RenderTexture(width,height,24){hideFlags=HideFlags.HideAndDontSave};
   }
   var view=SceneView.lastActiveSceneView;
   var sv=view?view.camera:null;
   bool photo=(mode==1||mode==3)&&sv;
   cam.transform.SetPositionAndRotation(photo?sv.transform.position:Vector3.zero,photo?sv.transform.rotation:Quaternion.Euler(-pitch,angle,0));
   cam.cullingMask=photo?sv.cullingMask:0;
   cam.orthographic=photo&&sv.orthographic;
   cam.orthographicSize=photo?sv.orthographicSize:5;
   cam.fieldOfView=photo?sv.fieldOfView:65;
   cam.nearClipPlane=photo?sv.nearClipPlane:.01f;
   cam.farClipPlane=photo?sv.farClipPlane:1000;
   cam.clearFlags=CameraClearFlags.Skybox;
   backdrop.material=sky;
   Set("Clock",clock);
   cam.targetTexture=rt;
   cam.aspect=(float)width/height;
   try {cam.Render();} finally {cam.targetTexture=null;}
  }
  void Slider(string key,string label,float max=1,float min=0){
   Set(key,EditorGUILayout.Slider(label,sky.GetFloat("_"+key),min,max));
  }
  void Tint(string k,string label){sky.SetColor(k,EditorGUILayout.ColorField(label,sky.GetColor(k)));}
  void Header(string s){GUILayout.Space(8);GUILayout.Label(s,EditorStyles.boldLabel);}
  void OnGUI(){
   if(GraphicsSettings.currentRenderPipeline!=null||!Shader.Find(Sky)){
    EditorGUILayout.HelpBox("Requires the Built-in Render Pipeline and the Vespera shader. Check the Console after import.",MessageType.Warning);return;
   }
   if(EditorApplication.isPlayingOrWillChangePlaymode){
    GUILayout.Label("Exit Play mode to edit your sky.");return;
   }
   if(!sky) {string selectedGuid=customThemeGuid;Preset(Mathf.Clamp(theme,0,Names.Length-1)); customThemeGuid=selectedGuid;var selected=ActiveCustomPath();if(!string.IsNullOrEmpty(selected)){source=AssetDatabase.LoadAssetAtPath<Material>(selected);sky.CopyPropertiesFromMaterial(source);} if(mode==3&&AvatarSky.Enabled) AvatarSky.LoadInto(sky);}
   float oldWidth=EditorGUIUtility.labelWidth;
   EditorGUIUtility.labelWidth=135;
   var title=new GUIStyle(EditorStyles.boldLabel){fontSize=18};
   GUILayout.Label("VESPERA   /   Sky Studio",title,GUILayout.Height(28));
   EditorGUI.DrawRect(GUILayoutUtility.GetRect(1,3),sky.GetColor("_Rim"));
   GUILayout.Space(5);
   mode=GUILayout.Toolbar(mode,new[]{"Preview","Photo","World","Avatar project"});
   var area=GUILayoutUtility.GetAspectRect(16f/9,GUILayout.MaxHeight(280));
   if(Event.current.type==EventType.Repaint){
    if(mode!=3) Render(480,270);
    if(mode!=3&&rt) GUI.DrawTexture(area,rt,ScaleMode.ScaleToFit); else EditorGUI.LabelField(area,"Avatar sky preview: use Scene view",EditorStyles.centeredGreyMiniLabel);
   }
   EditorGUILayout.BeginHorizontal();
   if(GUILayout.Button(paused?"Play":"Pause",GUILayout.Width(65))) paused=!paused;
   if(GUILayout.Button("Save 1080p PNG")) Photo();
   if(GUILayout.Button("Reset theme")) {Preset(theme);AvatarSync();}
   EditorGUILayout.EndHorizontal();
   scroll=EditorGUILayout.BeginScrollView(scroll);
   if(mode==1) EditorGUILayout.HelpBox("Frame your avatar in Scene view with F. This camera follows that view in 16:9 and includes visible scenery. Lighting stays as authored.",MessageType.Info);
   else {
    angle=EditorGUILayout.Slider("Preview yaw",angle,-180,180);
    pitch=EditorGUILayout.Slider("Preview tilt",pitch,-80,80);
   }
   if(mode==2) WorldUI();
   if(mode==3){
    Header("Avatar project / automatic background");
    EditorGUILayout.HelpBox("Scene view only. Settings are remembered per project without saving the scene. Enable Skybox in Scene view Effects if needed.",MessageType.Info);
    bool enabled=EditorGUILayout.ToggleLeft("Automatically show my sky",AvatarSky.Enabled);
    if(enabled!=AvatarSky.Enabled){AvatarSky.Enabled=enabled;if(enabled) AvatarSky.Store(sky);else AvatarSky.Clear();}
    if(GUILayout.Button("Apply sky to avatar scene")){AvatarSky.Enabled=true;AvatarSky.Store(sky);}
    if(GUILayout.Button("Restore normal Scene view")){AvatarSky.Enabled=false;AvatarSky.Clear();}
   }
   Header("01    /    Themes");
   int choice=GUILayout.SelectionGrid(theme,Names,2,GUILayout.Height(Mathf.Ceil(Names.Length/2f)*25));
   if(choice!=theme){Preset(choice);AvatarSync();}
   Header("02    /    Palette");
   Tint("_Zenith","Zenith");Tint("_Rim","Horizon");Tint("_Floor","Lower sky");Tint("_LightTint","Moon and glow");
   Slider("Gain","Exposure",4);Slider("Yaw","Rotation",360);
   var tex=(Texture2D)sky.GetTexture("_Panorama");
   var next=(Texture2D)EditorGUILayout.ObjectField("2:1 panorama / HDRI",tex,typeof(Texture2D),false);
   if(next!=tex){sky.SetTexture("_Panorama",next); Set("Mix",next?1:0);}
   if(next) Slider("Mix","Image blend");
   Header("03    /    Sky and motion");
   Slider("Moon","Moon radius",.34f);Slider("Height","Moon elevation",1.5f,-.2f);
   Set("MoonPhase",EditorGUILayout.Popup("Moon phase",Mathf.Clamp(Mathf.RoundToInt(sky.GetFloat("_MoonPhase")),0,7),new[]{"Full","Waxing crescent","Waning crescent","First quarter","New","Waxing gibbous","Waning gibbous","Last quarter"})); Slider("MoonAzimuth","Moon direction",360); Slider("MoonGlow","Moon glow",2); Slider("MoonDetail","Lunar surface detail"); var moonTex=(Texture2D)EditorGUILayout.ObjectField("Moon surface image",sky.GetTexture("_MoonTexture"),typeof(Texture2D),false); if(moonTex!=sky.GetTexture("_MoonTexture"))sky.SetTexture("_MoonTexture",moonTex);
   Slider("Stars","Stars",2);Slider("Galaxy","Milky Way");Slider("Meteor","Shooting stars");
   Slider("Clouds","Clouds");Slider("Rain","Rain streaks");Slider("Snow","Snow");
   Slider("RainSpeed","Rain speed",3,.1f);Slider("SnowSpeed","Snow speed",3,.1f);Slider("WeatherSize","Weather size",2,.3f); Slider("RainLength","Rain length",3,.3f); Slider("Wind","Wind direction",1,-1);
   Slider("Speed","Motion speed",3);Slider("Cycle","Day cycle (min)",60);
   GUILayout.Label("Set day cycle to zero for constant lighting in the sky.",EditorStyles.wordWrappedMiniLabel);
   CustomThemesUI();
   source=(Material)EditorGUILayout.ObjectField("Load from",source,typeof(Material),false);
   using(new EditorGUI.DisabledScope(!source||source.shader!=sky.shader)){
    if(GUILayout.Button("Load Vespera settings")) {sky.CopyPropertiesFromMaterial(source);Set("Bake",0);customThemeGuid=AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(source));AvatarSync();}
   }
   if(GUILayout.Button("Bake 2048 × 1024 panorama + material")) Selection.activeObject=SaveMaterial(true);
   if(mode==3&&AvatarSky.Enabled&&GUI.changed) AvatarSky.Store(sky);
   GUILayout.Space(12); GUILayout.Label("VESPERA    1.5     /     Ksyusha (Ксюша)",EditorStyles.centeredGreyMiniLabel);
   EditorGUILayout.EndScrollView();
   EditorGUIUtility.labelWidth=oldWidth;
  }
  static byte[] Png(RenderTexture target){
   var prev=RenderTexture.active;
   var image=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
   try{
    RenderTexture.active=target;
    image.ReadPixels(new Rect(0,0,target.width,target.height),0,0);
    image.Apply();
    return image.EncodeToPNG();
   }finally{ RenderTexture.active=prev;DestroyImmediate(image); }
  }
  void Photo(){
   string path=EditorUtility.SaveFilePanel("Save photo","","Vespera-"+Names[theme],"png");
   if(string.IsNullOrEmpty(path)) return;
   Render(1920,1080);
   File.WriteAllBytes(path,Png(rt));
   EditorUtility.RevealInFinder(path);
  }
  Material SaveMaterial(bool bake){
   if(!AssetDatabase.IsValidFolder(Root)) AssetDatabase.CreateFolder("Assets","Vespera Outputs");
   string name=Root+"/"+Names[theme]+(bake?" Static":"");
   Material output;
   if(bake){
    var shader=Shader.Find("Skybox/Panoramic");
    if(!shader) throw new InvalidOperationException("Skybox/Panoramic is missing.");
    string file=AssetDatabase.GenerateUniqueAssetPath(name+".png");
    var tmp=RenderTexture.GetTemporary(2048,1024,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
    var old=RenderTexture.active;
    bool srgb=GL.sRGBWrite;
    try{
     Set("Clock",clock);Set("Bake",1);
     GL.sRGBWrite=QualitySettings.activeColorSpace==ColorSpace.Linear;
     Graphics.Blit(Texture2D.blackTexture,tmp,sky,0);
     File.WriteAllBytes(file,Png(tmp));
    }finally{
     Set("Bake",0);GL.sRGBWrite=srgb;RenderTexture.active=old;RenderTexture.ReleaseTemporary(tmp);
    }
    AssetDatabase.ImportAsset(file,ImportAssetOptions.ForceSynchronousImport);
    var importer=(TextureImporter)AssetImporter.GetAtPath(file);
    importer.wrapModeU=TextureWrapMode.Repeat;importer.wrapModeV=TextureWrapMode.Clamp;
    importer.mipmapEnabled=true;importer.maxTextureSize=2048;importer.SaveAndReimport();
    output=new Material(shader);
    output.SetTexture("_MainTex",AssetDatabase.LoadAssetAtPath<Texture2D>(file));
   }else{
    output=new Material(sky){hideFlags=HideFlags.None};
    output.SetFloat("_Clock",-1);output.SetFloat("_Bake",0);
   }
   AssetDatabase.CreateAsset(output,AssetDatabase.GenerateUniqueAssetPath(name+".mat"));
   EditorGUIUtility.PingObject(output);
   return output;
  }
  [Serializable] class Snapshot {
   public string path;
   public int originalId;
   public bool hadSky,hasFog;
   public int ambientMode,fogMode;
   public Color top,mid,bottom,fogColor;
   public float thickness;
  }
  void WorldUI(){
   Header("World    /    Active scene");
   Scene scene=SceneManager.GetActiveScene();
   GUILayout.Label(scene.name,EditorStyles.boldLabel);
   lite=EditorGUILayout.ToggleLeft("Static panorama for Quest",lite);
   lighting=EditorGUILayout.ToggleLeft("Match ambient lighting to palette",lighting);
   fog=EditorGUILayout.ToggleLeft("Add exponential fog",fog);
   if(fog) density=EditorGUILayout.Slider("Fog density",density,.001f,.08f);
   bool ready=!string.IsNullOrEmpty(scene.path)&&PrefabStageUtility.GetCurrentPrefabStage()==null;
   if(!ready) EditorGUILayout.HelpBox("Save the scene and exit Prefab mode before applying.",MessageType.Info);
   string key="Vespera.Original."+scene.path;
   using(new EditorGUI.DisabledScope(!ready)){
    if(GUILayout.Button(lite?"Bake and apply to world":"Apply animated sky to world",GUILayout.Height(30))){
     var mat=SaveMaterial(lite);
     if(string.IsNullOrEmpty(SessionState.GetString(key,""))){
      var original=new Snapshot{originalId=RenderSettings.skybox?RenderSettings.skybox.GetInstanceID():0,path=AssetDatabase.GetAssetPath(RenderSettings.skybox),hadSky=RenderSettings.skybox!=null,
       ambientMode=(int)RenderSettings.ambientMode,top=RenderSettings.ambientSkyColor,mid=RenderSettings.ambientEquatorColor,
       bottom=RenderSettings.ambientGroundColor,hasFog=RenderSettings.fog,fogColor=RenderSettings.fogColor,
       fogMode=(int)RenderSettings.fogMode,thickness=RenderSettings.fogDensity};
      SessionState.SetString(key,JsonUtility.ToJson(original));
     }
     RenderSettings.skybox=mat;
     if(lighting){
      RenderSettings.ambientMode=AmbientMode.Trilight;
      RenderSettings.ambientSkyColor=sky.GetColor("_Zenith");
      RenderSettings.ambientEquatorColor=sky.GetColor("_Rim");
      RenderSettings.ambientGroundColor=sky.GetColor("_Floor");
     }
     if(fog){
      RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Exponential;
      RenderSettings.fogColor=sky.GetColor("_Rim");RenderSettings.fogDensity=density;
     }
     Finish(scene);
    }
    string data=SessionState.GetString(key,"");
    using(new EditorGUI.DisabledScope(string.IsNullOrEmpty(data))){
     if(GUILayout.Button("Restore first sky, ambient and fog this session")){
      var b=JsonUtility.FromJson<Snapshot>(data);
      var original=b.hadSky?EditorUtility.InstanceIDToObject(b.originalId) as Material:null;
      if(!original&&!string.IsNullOrEmpty(b.path)&&b.path.StartsWith("Assets/")) original=AssetDatabase.LoadAssetAtPath<Material>(b.path);
      if(b.hadSky&&!original) EditorUtility.DisplayDialog("Vespera","Original material unavailable. Reopen the saved scene without saving changes.","OK");
      else{
       RenderSettings.skybox=original;
       RenderSettings.ambientSkyColor=b.top;RenderSettings.ambientEquatorColor=b.mid;RenderSettings.ambientGroundColor=b.bottom;
       RenderSettings.ambientMode=(AmbientMode)b.ambientMode;
       RenderSettings.fog=b.hasFog;RenderSettings.fogColor=b.fogColor;RenderSettings.fogMode=(FogMode)b.fogMode;RenderSettings.fogDensity=b.thickness;
       SessionState.EraseString(key);Finish(scene);
      }
     }
    }
   }
   GUILayout.Label("Apply changes the open scene. Save it manually to keep changes.",EditorStyles.wordWrappedMiniLabel);
  }
  static void Finish(Scene scene){
   EditorSceneManager.MarkSceneDirty(scene);SceneView.RepaintAll();
  }
 }
 [InitializeOnLoad] static class AvatarSky {
  static string Key=>"Vespera.SafeAuto."+Application.dataPath;
  static Material material;
  static string lastJson,lastTexture,lastMoonTexture;
  static double next;
  sealed class CameraState { public Skybox box; public bool added, enabled; public Material original; public CameraClearFlags flags; }
  static readonly System.Collections.Generic.Dictionary<Camera,CameraState> cameras=new System.Collections.Generic.Dictionary<Camera,CameraState>();
  public static bool Enabled {get=>EditorPrefs.GetBool(Key+".enabled",false);set=>EditorPrefs.SetBool(Key+".enabled",value);}
  static AvatarSky(){
   // Scene cameras are updated outside GUI rendering.
   EditorApplication.update+=Tick;
   AssemblyReloadEvents.beforeAssemblyReload+=Clear;
   EditorApplication.quitting+=Clear;
   EditorApplication.playModeStateChanged+=state=>{if(state==PlayModeStateChange.ExitingEditMode) Clear();};
  }
  public static void LoadInto(Material target){
   string data=EditorPrefs.GetString(Key+".material","");
   if(!string.IsNullOrEmpty(data)) EditorJsonUtility.FromJsonOverwrite(data,target);
   string path=EditorPrefs.GetString(Key+".texture","");
   target.SetTexture("_Panorama",string.IsNullOrEmpty(path)?null:AssetDatabase.LoadAssetAtPath<Texture2D>(path));
   string moonPath=EditorPrefs.GetString(Key+".moonTexture","");
   target.SetTexture("_MoonTexture",string.IsNullOrEmpty(moonPath)?null:AssetDatabase.LoadAssetAtPath<Texture2D>(moonPath));
   target.SetFloat("_Bake",0);target.SetFloat("_Clock",-1);
  }
  public static void Store(Material source){
   if(!source) return;
   if(!material) material=new Material(source){hideFlags=HideFlags.HideAndDontSave};
   material.CopyPropertiesFromMaterial(source);material.SetFloat("_Clock",-1);material.SetFloat("_Bake",0);
   string data=EditorJsonUtility.ToJson(material),path=AssetDatabase.GetAssetPath(source.GetTexture("_Panorama"));
   string moonPath=AssetDatabase.GetAssetPath(source.GetTexture("_MoonTexture"));
   if(data==lastJson&&path==lastTexture&&moonPath==lastMoonTexture)return;
   lastJson=data;lastTexture=path;lastMoonTexture=moonPath;
   EditorPrefs.SetString(Key+".material",data);EditorPrefs.SetString(Key+".texture",path);
   EditorPrefs.SetString(Key+".moonTexture",moonPath);
   SceneView.RepaintAll();
  }
  static void Tick(){if(!Enabled||EditorApplication.isPlayingOrWillChangePlaymode)return; if(EditorApplication.timeSinceStartup<next)return;next=EditorApplication.timeSinceStartup+.2;foreach(SceneView view in SceneView.sceneViews) if(view) Draw(view);if(material)material.SetFloat("_Clock",(float)EditorApplication.timeSinceStartup);SceneView.RepaintAll();}
  static void Draw(SceneView view){
   if(!Enabled||EditorApplication.isPlayingOrWillChangePlaymode||GraphicsSettings.currentRenderPipeline!=null)return;
   if(!material){var shader=Shader.Find("Vespera/Celestial Sky");if(!shader)return;material=new Material(shader){hideFlags=HideFlags.HideAndDontSave};LoadInto(material);}
   var camera=view.camera;if(!camera)return;
   if(!cameras.TryGetValue(camera,out var state)||!state.box){
    var box=camera.GetComponent<Skybox>();bool added=!box;
    if(added){box=camera.gameObject.AddComponent<Skybox>();box.hideFlags=HideFlags.HideAndDontSave;}
    state=new CameraState{box=box,added=added,enabled=box.enabled,original=box.material,flags=camera.clearFlags};cameras[camera]=state;
   }
   if(state.box){state.box.enabled=true;state.box.material=material;camera.clearFlags=CameraClearFlags.Skybox;}
  }
  public static void Clear(){
   foreach(var pair in cameras){var state=pair.Value;if(pair.Key)pair.Key.clearFlags=state.flags;if(!state.box)continue;if(state.added)UnityEngine.Object.DestroyImmediate(state.box);else{state.box.material=state.original;state.box.enabled=state.enabled;}}
   cameras.Clear();if(material)UnityEngine.Object.DestroyImmediate(material);material=null;lastJson=null;lastTexture=null;lastMoonTexture=null;SceneView.RepaintAll();
  }
 }

}
