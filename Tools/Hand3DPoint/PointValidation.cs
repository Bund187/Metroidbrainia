using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Metroidbrainia.Hand3DExperiment;
using Metroidbrainia.Hand3DExperiment.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace Metroidbrainia
{
    public static class PointValidation
    {
        const BindingFlags Flags=BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
        [Serializable] class Row { public string name,status,detail; }
        [Serializable] class Report { public string runId,scope; public int assertions; public float maxTipError; public Row[] cases; }
        [Serializable] class Preparation { public string runId,fingertip,bellSequence,door; public Vector3 offset; public int bindings; public string[] originalComponents; }
        static readonly List<Row> rows=new List<Row>();static int checks;static float maxTipError;
        static string RunId(){var args=Environment.GetCommandLineArgs();return args[Array.IndexOf(args,"-phase5RunId")+1];}
        static T Get<T>(object o,string name)=>(T)o.GetType().GetField(name,Flags).GetValue(o);
        static void Set(object o,string name,object value)=>o.GetType().GetField(name,Flags).SetValue(o,value);
        static object Call(object o,string name,params object[] args)=>o.GetType().GetMethods(Flags).Single(m=>m.Name==name && m.GetParameters().Length==args.Length).Invoke(o,args);
        static void Check(bool value,string message){if(!value)throw new Exception(message);checks++;}
        static string caseFilter;
        static bool Selected(string name)=>string.IsNullOrEmpty(caseFilter) || System.Text.RegularExpressions.Regex.IsMatch(name,"^"+System.Text.RegularExpressions.Regex.Escape(caseFilter).Replace("\\*",".*").Replace("\\?",".")+"$",System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        static void Case(string name,Action test){if(!Selected(name))return;try{test();rows.Add(new Row{name=name,status="PASS"});}catch(Exception e){Debug.LogException(e);rows.Add(new Row{name=name,status="FAIL",detail=e.ToString()});}}
        static Hand3DRig Load(){EditorSceneManager.OpenScene("Assets/Scenes/TestArmScene.unity");return Object.FindObjectsByType<Hand3DRig>().Single();}
        public static void Prepare()
        {
            Hand3DPoseConversion.IsolatedRoot();try
            {
                var rig=Load();var scene=rig.gameObject.scene;Hand3DPointPreparation.Prepare(rig);
                string sequence="",doorPath="";
                // Read the original puzzle's configuration, never its state or another map subsystem.
                var prototype=EditorSceneManager.OpenScene("Assets/Scenes/Prototype.unity",OpenSceneMode.Additive);
                try
                {
                    var original=prototype.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<BellSequencePuzzle>(true)).Single();
                    var source=new SerializedObject(original);var required=source.FindProperty("requiredSequence");
                    var bells=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<BellInteractable>(true)).ToDictionary(b=>Hand3DPointPreparation.Path(b.transform));
                    var existing=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<BellSequencePuzzle>(true)).SingleOrDefault();
                    if(existing==null)
                    {
                        var go=new GameObject("Hand3DPointBellSequence");SceneManager.MoveGameObjectToScene(go,scene);existing=go.AddComponent<BellSequencePuzzle>();
                    }
                    var puzzle=new SerializedObject(existing);puzzle.FindProperty("requiredSequence").arraySize=required.arraySize;
                    var names=new List<string>();
                    for(int i=0;i<required.arraySize;i++)
                    {
                        var originalBell=(BellInteractable)required.GetArrayElementAtIndex(i).objectReferenceValue;
                        var bell=bells[Hand3DPointPreparation.Path(originalBell.transform)];names.Add(bell.name);
                        puzzle.FindProperty("requiredSequence").GetArrayElementAtIndex(i).objectReferenceValue=bell;
                        var b=new SerializedObject(bell);b.FindProperty("puzzle").objectReferenceValue=existing;b.ApplyModifiedPropertiesWithoutUndo();
                    }
                    var originalDoor=(DoorHandInteractable)source.FindProperty("targetDoor").objectReferenceValue;doorPath=Hand3DPointPreparation.Path(originalDoor.transform);
                    puzzle.FindProperty("targetDoor").objectReferenceValue=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<DoorHandInteractable>(true)).Single(d=>Hand3DPointPreparation.Path(d.transform)==doorPath);
                    puzzle.ApplyModifiedPropertiesWithoutUndo();sequence=string.Join(" -> ",names);
                }
                finally{EditorSceneManager.CloseScene(prototype,true);}
                EditorSceneManager.SaveScene(scene,"Assets/PointConfigured.unity",true);
                var adapter=rig.GetComponent<Hand3DPointInteractor>();
                File.WriteAllText("point-preparation.json",JsonUtility.ToJson(new Preparation{runId=RunId(),fingertip=Hand3DPointPreparation.Path(adapter.PointFingertip),offset=Get<Vector3>(adapter,"fingertipOffset"),bindings=Get<Hand3DPointInteractor.Target[]>(adapter,"targets").Length,bellSequence=sequence,door=doorPath,originalComponents=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<IHandActionInteractable>(true)).Select(c=>c.GetType().Name).ToArray()},true));
                EditorApplication.Exit(0);
            }
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
        public static void Run()
        {
            Hand3DPoseConversion.IsolatedRoot();
            rows.Clear();checks=0;maxTipError=0;
            var args=Environment.GetCommandLineArgs();int selection=Array.IndexOf(args,"-pointCase");
            caseFilter=selection>=0?args[selection+1]:null;
            Case("configured_scene_and_original_puzzle",Configured);
            foreach(bool universal in new[]{false,true})
            {
                bool u=universal;
                foreach(var origin in new[]{Hand3DActionInput.Mouse,Hand3DActionInput.Gamepad})
                {var source=origin;Case("bell_"+u+"_"+origin,()=>Bell(u,source));Case("switch_"+u+"_"+origin,()=>Switch(u,source));
                    Case("auto_bell_"+u+"_"+origin,()=>Bell(u,source,false));Case("auto_switch_"+u+"_"+origin,()=>Switch(u,source,false));}
                foreach(string scenario in new[]{"empty","beside","original_reach","override_reach","positive_tolerance","aligned","disabled_front","destroyed","destroyed_before","collider_disabled_before","receiver_disabled_before","late_blocker","duplicate_targets","closed_door","parent_receiver","trigger_receiver","player_collider","other_scene"})
                {string test=scenario;Case("auto_"+test+"_"+u,()=>Automatic(u,test));}
                foreach(string scenario in new[]{"no_target","reach","wall","trigger","several","tie","rapid_tip","viewmodel_far","handedit","no_control","door","document","cancel","disable","move_target","gesture_before","disabled_target","blocked_layers","invisible_tip","gesture_after"})
                {string test=scenario;Case(test+"_"+u,()=>Scenario(u,test));}
                Case("32_masks_"+u,()=>Masks(u));Case("bell_puzzle_"+u,()=>Puzzle(u));
                Case("reentrant_single_activation_"+u,()=>Reentrant(u));
                Case("animated_geometric_fingertip_"+u,()=>Geometry(u));
            }
            foreach(string scenario in new[]{"door_without_documents","door_wall","document","document_wall"})
            {
                string test=scenario;Case("contact_regression_"+test,()=>
                {
                    var result=typeof(Phase1Validation).GetMethod("Scenario",Flags).Invoke(null,new object[]{test,false});
                    Check(Get<string>(result,"outcome")== (test.EndsWith("_wall")?"False":"True"),"Existing contact changed: "+test);
                });
            }
            foreach(string scenario in new[]{"pickup_return","manual","several","duplicates","activation","spawn","reach","wall","initial_state","other_scene","source_refresh","occupied"})
            {string test=scenario;Case("document_auto_"+test,()=>AutomaticDocument(test));}
            Case("document_auto_related_contacts",()=>
            {
                foreach(string test in new[]{"door_without_documents","door_wall","document","document_wall"})
                {
                    var result=typeof(Phase1Validation).GetMethod("Scenario",Flags).Invoke(null,new object[]{test,false});
                    Check(Get<string>(result,"outcome")== (test.EndsWith("_wall")?"False":"True"),"Related contact changed: "+test);
                }
            });
            Case("document_auto_point_compatibility",()=>Bell(true,Hand3DActionInput.Mouse,false));
            foreach(string scenario in new[]{"initial","manual","activated_slow","spawned_fast","registered_fast","source_reach","no_contact","far","wall","dense"})
            {string test=scenario;Case("document_response_"+test,()=>DocumentResponse(test));}
            foreach(string scenario in new[]{"off","throttle","references","not_ready","reach","obstacle","pickup","handedit","projection","display","callback_destroyed","display_transition"})
            {string test=scenario;Case("document_diagnostic_"+test,()=>DocumentDiagnostics(test));}
            foreach(bool universal in new[]{false,true})
                foreach(bool mouse in new[]{false,true})
                    foreach(string scenario in new[]{"held","released","late_press","pause","handedit","rapid","release_after"})
                    {bool u=universal,m=mouse;string test=scenario;Case("ok_restore_"+test+"_"+m+"_"+u,()=>OKRestore(u,m,test));}
            foreach(string scenario in new[]{"state","projection","multiple","render_wide","render_tall","restoration","permanent_reveal","permanent_hide","extra_geometry","extra_mixed","physics_while","physics_reveal","physics_hide","physics_keep","physics_conflict","diagnostic_capsule_reveal","diagnostic_capsule_hide","diagnostic_capsule_perspective","diagnostic_filters"})
            { string test=scenario;Case("ok_reveal_"+test,()=>OKReveal(test)); }
            foreach(string test in new[]{"standard","mobile","ssd","mobile_ssd"})
            {string shader=test;Case("ok_reveal_tmp_"+shader,()=>OKReveal("tmp_"+shader));}
            Case("ok_reveal_tmp_bathtub_save_compatibility",()=>BathtubPuzzle(true));
            Case("bathtub_sequence",()=>BathtubPuzzle(false));
            Case("bathtub_save_restore",()=>BathtubPuzzle(true));
            foreach(bool universal in new[]{false,true})
                foreach(string scenario in new[]{"mouse","gamepad","wrong_pose","handedit","occupied","pause","disable","cancel","presentation","rapid","cinemachine","configuration","controls","compatibility","calibration_anchor","calibration_layout","calibration_clipped","calibration_persistence"})
                {bool u=universal;string test=scenario;Case("ok_view_"+test+"_"+u,()=>OKView(u,test));}
            if(rows.Count==0)rows.Add(new Row{name="selection",status="FAIL",detail="No Point cases match: "+caseFilter});
            File.WriteAllText("point-results.json",JsonUtility.ToJson(new Report{runId=RunId(),scope="Isolated Unity numeric/state tests; input origin intentions Mouse/Gamepad, not physical devices or Game visual approval.",assertions=checks,maxTipError=maxTipError,cases=rows.ToArray()},true));
            EditorApplication.Exit(rows.Any(r=>r.status=="FAIL")?1:0);
        }
        sealed class Fixture
        {
            public object original;public Hand3DRig rig;public Hand3DPoseActions actions;public Hand3DArmMovement arm;public Hand3DInputController input;
            public Hand3DPointInteractor point;public Hand3DFingerState state;public Camera camera;public Vector2 center;
            public Hand3DInteractionCoordinator coordinator;public Hand3DInteractionPose interaction;public MonoBehaviour door,document;
        }
        static Fixture Create(bool universal)
        {
            var original=typeof(Phase1Validation).GetMethod("Create",Flags).Invoke(null,new object[]{false});
            var rig=Get<Hand3DRig>(original,"rig");var arm=Get<Hand3DArmMovement>(original,"movement");var actions=rig.GetComponent<Hand3DPoseActions>();
            Call(actions,"OnDisable");Call(actions,"OnEnable");if(universal)rig.SelectPoseSystem(Hand3DRig.PoseSystem.Universal);
            var point=rig.GetComponent<Hand3DPointInteractor>();var marker=Get<Transform>(original,"marker");Set(point,"pointFingertip",marker);Set(point,"fingertipOffset",Vector3.zero);
            var camera=Get<Camera>(original,"camera");Get<Hand3DContactDetection>(point,"detection").Configure(camera,marker,Get<UnityEngine.UI.RawImage>(original,"armImage"),null,Vector2.zero,Physics.DefaultRaycastLayers);
            var click=AssetDatabase.LoadAssetAtPath<Hand3DPointClickAction>(Hand3DPointPreparation.Folder+"/TestArmPointClick.asset");
            var world=AssetDatabase.LoadAssetAtPath<Hand3DPointWorldAction>(Hand3DPointPreparation.Folder+"/TestArmPointWorld.asset");
            Set(actions,"bindings",new[]{new Hand3DPoseActions.Binding{gesture=(FlexedFingers)29,actions=new Hand3DGestureAction[]{click,world,world}}});
            var f=new Fixture{original=original,rig=rig,arm=arm,actions=actions,point=point,state=rig.GetComponent<Hand3DFingerState>(),camera=camera,center=Get<Vector2>(original,"center"),input=Get<Hand3DInputController>(original,"input"),coordinator=rig.GetComponent<Hand3DInteractionCoordinator>(),interaction=rig.GetComponent<Hand3DInteractionPose>(),door=Get<MonoBehaviour>(original,"door"),document=Get<MonoBehaviour>(original,"document")};
            Set(point,"targets",Array.Empty<Hand3DPointInteractor.Target>());Mask(f,29);Move(f,f.center);return f;
        }
        static void Mask(Fixture f,int mask){for(int i=0;i<5;i++)f.state.SetFlexed((Finger)i,(mask&(1<<i))!=0);Call(f.rig,"RequestTransition");Call(f.rig,"UpdateRig",1f);}
        static void Move(Fixture f,Vector2 screen)=>Call(f.original,"Move",screen);
        static void Finish(Fixture f){Call(f.actions,"Tick",1f);Call(f.rig,"UpdateRig",1f);}
        static void Bind(Fixture f,float tolerance,params MonoBehaviour[] targets)=>Set(f.point,"targets",targets.Select(t=>new Hand3DPointInteractor.Target{receiver=t,collider=t.GetComponent<Collider>(),maximumDistance=1.8f,tolerancePixels=tolerance}).ToArray());
        static T ObjectAt<T>(Fixture f,Vector2 screen,float depth) where T:Component
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Sphere);go.name=typeof(T).Name;go.transform.position=f.camera.ScreenToWorldPoint(new Vector3(screen.x,screen.y,depth));go.transform.localScale=Vector3.one*.03f;
            return go.AddComponent<T>();
        }
        static BellInteractable MakeBell(Fixture f,Vector2 screen,float depth=.7f){var bell=ObjectAt<BellInteractable>(f,screen,depth);Call(bell,"Awake");return bell;}
        static void Configured()
        {
            var rig=Load();var adapter=rig.GetComponent<Hand3DPointInteractor>();Check(adapter!=null,"Missing Point adapter");
            string saved=EditorJsonUtility.ToJson(adapter),savedActions=EditorJsonUtility.ToJson(rig.GetComponent<Hand3DPoseActions>());
            Hand3DPointPreparation.Prepare(rig);Check(EditorJsonUtility.ToJson(adapter)==saved && EditorJsonUtility.ToJson(rig.GetComponent<Hand3DPoseActions>())==savedActions,"Preparation overwrote existing calibration/bindings");
            Check(adapter.PointFingertip==rig.Fingers.Single(f=>f.Finger==Finger.Index).Joints.Last().Bone,"Wrong index distal reference");
            Check(adapter.PointFingertip.IsChildOf(rig.GetComponent<Hand3DArmMovement>().Hand),"Tip outside wrist hierarchy");
            Check(Get<Hand3DPointInteractor.Target[]>(adapter,"targets").Length==5,"Expected four bell and one switch collider bindings");
            var bindings=Get<Hand3DPoseActions.Binding[]>(rig.GetComponent<Hand3DPoseActions>(),"bindings");Check(bindings.Single(b=>b.gesture==(FlexedFingers)29).actions.Count(a=>a is Hand3DPointWorldAction)==1,"Duplicate Point world binding");
            var puzzle=Object.FindObjectsByType<BellSequencePuzzle>().Single();var data=new SerializedObject(puzzle);
            Check(data.FindProperty("requiredSequence").arraySize==4,"Missing bell sequence");
            for(int i=0;i<4;i++){var bell=(BellInteractable)data.FindProperty("requiredSequence").GetArrayElementAtIndex(i).objectReferenceValue;Check(bell.name=="BellHinge "+(i+1),"Original sequence changed");Check(Get<BellSequencePuzzle>(bell,"puzzle")==puzzle,"Bell not connected to original puzzle logic");}
            Check(Hand3DPointPreparation.Path(((DoorHandInteractable)data.FindProperty("targetDoor").objectReferenceValue).transform)=="Mansion/Floor 1/Entrance/Wall_Door_ClosedDoor/DoorHinge","Wrong puzzle door");
        }
        static void Bell(bool universal,Hand3DActionInput input,bool registered=true)
        {
            var f=Create(universal);var bell=MakeBell(f,f.center);if(registered)Bind(f,0,bell);
            var sequence=new GameObject("Counter puzzle").AddComponent<BellSequencePuzzle>();Set(sequence,"requiredSequence",new List<BellInteractable>{bell,bell,bell,bell});Set(bell,"puzzle",sequence);
            int originalEvents=0;f.rig.GetComponent<Hand3DPoseRecognizer>().CurrentPose.OnAction.AddListener(()=>originalEvents++);
            Check(f.actions.TryExecute(input),"Point request rejected");Check(f.point.LastAccepted && Get<bool>(bell,"swinging"),"Bell original API not executed");
            Check(sequence.NextExpectedIndex==1 && originalEvents==1,"Duplicate activation/event from duplicated world action definitions");
            Check(!f.actions.TryExecute(input) && sequence.NextExpectedIndex==1,"Same active click retriggered bell");
            Call(f.actions,"Tick",.04f);Check(f.actions.PointClickWeight>0,"PointClick animation missing");
            Check(f.state.Current==(FlexedFingers)29 && !f.coordinator.IsOccupied && !f.interaction.IsGrabbing,"Point changed pose/lease");
            Finish(f);Move(f,f.center);Set(bell,"currentAngle",12f);Set(bell,"previousAngle",20f);Set(bell,"swinging",true);
            Check(f.actions.TryExecute(input) && sequence.NextExpectedIndex==2,"Repeated bell strike blocked");
            Check(Get<float>(bell,"cosineAmplitude")==12f && Get<float>(bell,"sineAmplitude")<0 && Get<float>(bell,"swingTime")==0,"Original repeat-strike swing behavior changed");
        }
        static void Switch(bool universal,Hand3DActionInput input,bool registered=true)
        {
            var f=Create(universal);var item=ObjectAt<LightSwitchInteractable>(f,f.center,.7f);var rocker=new GameObject("Rocker").transform;rocker.SetParent(item.transform,false);
            var light=new GameObject("Controlled light").AddComponent<Light>();Set(item,"switchTransform",rocker);Set(item,"controlledLights",new[]{light});Set(item,"onLocalEulerAngles",new Vector3(180,0,0));Call(item,"Awake");if(registered)Bind(f,0,item);
            int on=0,off=0;item.OnTurnedOn.AddListener(()=>on++);item.OnTurnedOff.AddListener(()=>off++);
            Check(f.actions.TryExecute(input) && item.IsOn && light.enabled && on==1 && off==0,"Switch original toggle/events not invoked exactly once");
            Finish(f);Move(f,f.center);Check(f.actions.TryExecute(input) && !f.point.LastAccepted && on==1 && item.IsOn,"Original moving lock bypassed");
            Finish(f);Call(item,"OnDisable");Move(f,f.center);Check(f.actions.TryExecute(input) && !item.IsOn && !light.enabled && off==1 && on==1,"Second accepted press did not switch off once");
            Call(item,"OnDisable");Check(Quaternion.Angle(rocker.localRotation,Quaternion.identity)<.01f,"Switch final off rotation changed");
        }
        static void Scenario(bool universal,string scenario)
        {
            var f=Create(universal);var bell=MakeBell(f,f.center,scenario=="reach"?2.1f:.7f);Bind(f,0,bell);
            if(scenario=="no_target"){Bind(f,0);Object.DestroyImmediate(bell.GetComponent<Collider>());}
            if(scenario=="wall" || scenario=="trigger")
            {var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.transform.position=f.camera.ScreenToWorldPoint(new Vector3(f.center.x,f.center.y,.35f));wall.transform.localScale=Vector3.one*.1f;wall.GetComponent<Collider>().isTrigger=scenario=="trigger";}
            if(scenario=="several" || scenario=="tie")
            {
                bell.transform.position=f.camera.ScreenToWorldPoint(new Vector3(f.center.x+20,f.center.y,.7f));bell.transform.localScale=Vector3.one*.008f;
                var other=MakeBell(f,f.center+Vector2.right*(scenario=="tie"?-20:40));other.transform.localScale=Vector3.one*.008f;Bind(f,60,bell,other);
                Check(f.actions.TryExecute() && !f.point.LastAccepted && !Get<bool>(bell,"swinging") && !Get<bool>(other,"swinging"),"Nearby manual targets activated without a fingertip hit");return;
            }
            if(scenario=="rapid_tip")Move(f,f.center+Vector2.right*300);
            if(scenario=="viewmodel_far")
            {
                f.rig.transform.position+=Vector3.right*100;f.arm.ArmCamera.transform.position+=Vector3.right*100;
                Check(Vector3.Distance(f.point.FingertipPosition,bell.transform.position)>50,"Fixture did not separate ViewModel from gameplay space");
                Check(f.actions.TryExecute() && f.point.LastAccepted,"Visual contact incorrectly required ViewModel/object world coincidence");return;
            }
            if(scenario=="disabled_target")bell.enabled=false;
            if(scenario=="blocked_layers")bell.gameObject.layer=2;
            if(scenario=="invisible_tip")Get<Transform>(f.original,"marker").position=f.arm.ArmCamera.transform.position-f.arm.ArmCamera.transform.forward*.1f;
            if(scenario=="handedit"){f.arm.ToggleMode();Call(f.arm,"UpdateMovement",1f);Call(f.rig,"UpdateRig",1f);Move(f,f.center);}
            if(scenario=="no_control")Set(f.input,"<IsArmModeActive>k__BackingField",false);
            if(scenario=="door" || scenario=="document")
            {Check(f.coordinator.TryAcquire(scenario=="door"?f.door:f.document,scenario=="door"?Hand3DInteractionState.Door:Hand3DInteractionState.Document,scenario=="door",Quaternion.identity),"Fixture could not acquire lease");Check(!f.actions.TryExecute() && !Get<bool>(bell,"swinging"),"Occupied hand activated Point");f.coordinator.CancelSession();return;}
            if(scenario=="cancel" || scenario=="disable" || scenario=="move_target" || scenario=="gesture_before")
            {
                var ev=ScriptableObject.CreateInstance<Hand3DEventAction>();var data=new SerializedObject(ev);data.FindProperty("priority").intValue=-10;data.ApplyModifiedPropertiesWithoutUndo();
                var binding=Get<Hand3DPoseActions.Binding[]>(f.actions,"bindings")[0];binding.actions=new[]{(Hand3DGestureAction)ev}.Concat(binding.actions).ToArray();
                if(scenario=="cancel")binding.onEvent.AddListener(f.actions.CancelAction);
                else if(scenario=="disable")binding.onEvent.AddListener(()=>f.point.enabled=false);
                else if(scenario=="gesture_before")binding.onEvent.AddListener(()=>Mask(f,3));
                else binding.onEvent.AddListener(()=>bell.transform.position=f.camera.transform.position+f.camera.transform.forward*3f);
                Check(f.actions.TryExecute() && !Get<bool>(bell,"swinging"),"Cancelled/disabled Point action still executed");Object.DestroyImmediate(ev);return;
            }
            if(scenario=="gesture_after")
            {Check(f.actions.TryExecute() && Get<bool>(bell,"swinging"),"Initial action failed");Mask(f,3);Check(!f.actions.IsRunning && f.state.Current==(FlexedFingers)3,"Changing gesture failed to cancel visual action");return;}
            Check(f.actions.TryExecute(),"Visual PointClick must remain available without world contact");
            Check(!Get<bool>(bell,"swinging"),"Invalid world contact activated bell: "+scenario);
            if(scenario=="rapid_tip")
            {Finish(f);Move(f,f.center);Check(f.actions.TryExecute() && Get<bool>(bell,"swinging"),"Fresh contact not sampled after rapid movement");}
        }
        static void OKView(bool universal,string scenario)
        {
            var f=Create(universal);Mask(f,3);
            var view=f.rig.gameObject.AddComponent<Hand3DOKView>();Call(view,"Awake");
            Set(f.input,"okView",view);Set(f.arm,"okView",view);Set(f.rig,"okView",view);
            var camera=new GameObject("OK world camera fixture").AddComponent<Camera>();camera.fieldOfView=67.125f;
            Set(view,"worldCamera",camera);float original=camera.fieldOfView;
            Unity.Cinemachine.CinemachineCamera virtualCamera=null;
            if(scenario=="cinemachine")
            {
                virtualCamera=new GameObject("OK Cinemachine fixture").AddComponent<Unity.Cinemachine.CinemachineCamera>();
                var lens=virtualCamera.Lens;lens.FieldOfView=53.75f;virtualCamera.Lens=lens;Set(view,"viewCamera",virtualCamera);original=lens.FieldOfView;
            }
            var definition=ScriptableObject.CreateInstance<Hand3DOKViewAction>();
            Set(f.actions,"bindings",new[]{new Hand3DPoseActions.Binding{gesture=(FlexedFingers)3,actions=new Hand3DGestureAction[]{definition}}});
            UnityEngine.InputSystem.InputAction[] gameplayFixture=null;
            try
            {
                if(scenario=="controls")
                {
                    // Editor state fixture: PlayerInput's Play-mode OnEnable has not run.
                    Set(Get<UnityEngine.InputSystem.PlayerInput>(f.input,"playerInput"),"m_InputActive",true);
                    gameplayFixture=Get<UnityEngine.InputSystem.InputAction[]>(f.input,"blockedGameplay");
                    for(int i=0;i<gameplayFixture.Length;i++)
                    {gameplayFixture[i]=new UnityEngine.InputSystem.InputAction("Gameplay fixture "+i,UnityEngine.InputSystem.InputActionType.Value);gameplayFixture[i].Enable();}
                    var starter=Get<StarterAssets.StarterAssetsInputs>(f.input,"starterInputs");starter.cursorInputForLook=true;
                    Call(f.input,"SetGameplayBlocked",true);
                }
                if(scenario=="configuration")
                {
                    string library=EditorJsonUtility.ToJson(f.rig.RuntimePoses);
                    Object.DestroyImmediate(view);
                    var originalBinding=new Hand3DPoseActions.Binding{gesture=(FlexedFingers)29,actions=new Hand3DGestureAction[]{AssetDatabase.LoadAssetAtPath<Hand3DPointClickAction>(Hand3DPointPreparation.Folder+"/TestArmPointClick.asset")}};
                    UnityEditor.Events.UnityEventTools.AddPersistentListener(originalBinding.onEvent,f.actions.CancelAction);
                    Set(f.actions,"bindings",new[]{originalBinding});
                    Hand3DOKViewPreparation.Prepare(f.rig);Hand3DOKViewPreparation.Prepare(f.rig);
                    view=f.rig.GetComponent<Hand3DOKView>();
                    var binding=Get<Hand3DPoseActions.Binding[]>(f.actions,"bindings").Single(b=>b.gesture==(FlexedFingers)3);
                    Check(binding.actions.Count(a=>a is Hand3DOKViewAction)==1 && f.rig.GetComponents<Hand3DOKView>().Length==1,"Preparation duplicated action/component");
                    var point=Get<Hand3DPoseActions.Binding[]>(f.actions,"bindings").Single(b=>b.gesture==(FlexedFingers)29);
                    Check(point.actions.Length==1 && point.actions[0] is Hand3DPointClickAction && point.onEvent.GetPersistentTarget(0)==f.actions && point.onEvent.GetPersistentMethodName(0)=="CancelAction","Preparation changed existing Point actions/events");
                    Check(EditorJsonUtility.ToJson(f.rig.RuntimePoses)==library,"Preparation changed runtime poses");return;
                }
                if(scenario=="wrong_pose"){Mask(f,29);f.actions.TryExecute();Check(!view.IsPresenting,"Non-OK entered viewer");return;}
                if(scenario=="handedit")
                {f.arm.ToggleMode();Call(f.arm,"UpdateMovement",1f);Call(f.rig,"UpdateRig",1f);f.actions.TryExecute();Check(!view.IsPresenting,"HandEdit entered viewer");return;}
                if(scenario=="occupied")
                {Check(f.coordinator.TryAcquire(f.door,Hand3DInteractionState.Door,true,Quaternion.identity),"Failed to create occupied hand");Check(!f.actions.TryExecute() && !view.IsPresenting,"Occupied hand entered viewer");return;}
                Check(f.actions.TryExecute(scenario=="gamepad"?Hand3DActionInput.Gamepad:Hand3DActionInput.Mouse),"OK request rejected");
                Check(view.IsPresenting && !f.coordinator.IsOccupied,"Viewer did not defer acquisition until dispatch completed");
                Call(view,"Tick",.05f,true);Call(f.arm,"UpdateMovement",.05f);Call(f.rig,"UpdateRig",.05f);
                Check(view.Weight>0 && view.Weight<1 && f.coordinator.Owns(view) && !f.input.IsArmModeActive,"Entry did not blend or release arm controls");
                if(scenario.StartsWith("calibration_"))Check(!view.TryAlignOpeningToScreenCenter(out _),"Calibration allowed a partial transition");
                Check(!f.coordinator.CanAcquire(f.door) && !f.coordinator.CanAcquire(f.document) && !f.actions.TryExecute(),"Viewer failed to exclude other interactions");
                Check(f.state.Current==(FlexedFingers)3,"Viewer changed logical fingers");
                if(scenario=="controls")
                {
                    var gameplay=Get<UnityEngine.InputSystem.InputAction[]>(f.input,"blockedGameplay");
                    Check(gameplay[0].enabled && gameplay[1].enabled && !Get<bool>(f.input,"gameplayBlocked"),"Viewer did not restore Look and Move");
                    var starter=Get<StarterAssets.StarterAssetsInputs>(f.input,"starterInputs");
                    Check(starter.cursorInputForLook,"Viewer still blocked camera look");
                    starter.MoveInput(new Vector2(.5f,.7f));starter.LookInput(new Vector2(1f,2f));
                }
                if(scenario=="pause")
                {
                    float before=view.Weight,fov=camera.fieldOfView;
                    var offset=Get<Vector3>(view,"openingOffsetInHand");
                    Vector3 opening=f.arm.ArmCamera.transform.InverseTransformPoint(f.arm.Hand.TransformPoint(offset));
                    Call(view,"Tick",1f,false);Check(view.Weight==before && camera.fieldOfView==fov && f.coordinator.Owns(view),"Pause/map changed viewer presentation");
                    f.arm.ArmCamera.transform.Rotate(0f,3f,0f,Space.World);Call(f.rig,"UpdateRig",0f);
                    Check(Vector3.Distance(opening,f.arm.ArmCamera.transform.InverseTransformPoint(f.arm.Hand.TransformPoint(offset)))<.0001f,"Unscaled camera update displaced paused viewer");
                    Call(view,"Tick",.05f,true);Check(view.Weight>before,"Viewer failed to resume after pause/map");
                }
                if(scenario=="disable" || scenario=="cancel")
                {
                    if(scenario=="disable"){view.enabled=false;Call(view,"OnDisable");}else f.coordinator.CancelSession();
                    Check(!view.IsPresenting && !f.coordinator.IsOccupied && camera.fieldOfView==original,"Cancellation did not restore camera/lease");return;
                }
                if(scenario=="rapid")
                {
                    Call(f.input,"ProcessOKViewInput",true,true);Check(!view.IsExiting,"Entry press also exited viewer");
                    Call(f.input,"ProcessOKViewInput",false,false);Call(f.input,"ProcessOKViewInput",true,true);Check(view.IsExiting,"Second press did not exit without R2");
                    Call(f.input,"ProcessOKViewInput",true,true);Check(view.IsExiting,"Repeated held input restarted viewer");
                }
                else
                {
                    Call(view,"Tick",1f,true);Call(f.arm,"UpdateMovement",.016f);Call(f.rig,"UpdateRig",.016f);
                    if(scenario.StartsWith("calibration_"))OKCalibration(f,view,camera,scenario);
                    if(scenario=="presentation")
                    {
                        var target=Get<Vector3>(view,"openingPosition");var offset=Get<Vector3>(view,"openingOffsetInHand");
                        Quaternion orientation=Quaternion.Inverse(f.arm.ArmCamera.transform.rotation)*f.arm.Hand.rotation;
                        for(int i=0;i<120;i++)
                        {
                            f.arm.ArmCamera.transform.Rotate(0f,.3f,0f,Space.World);
                            Call(view,"Tick",1f/60,true);Call(f.arm,"UpdateMovement",1f/60);Call(f.rig,"UpdateRig",1f/60);
                            Check(Vector3.Distance(f.arm.ArmCamera.transform.InverseTransformPoint(f.arm.Hand.TransformPoint(offset)),target)<.0001f,"Opening drifted away from camera-space target");
                            Check(Quaternion.Angle(orientation,Quaternion.Inverse(f.arm.ArmCamera.transform.rotation)*f.arm.Hand.rotation)<.01f,"Full viewer hand orientation drifted");
                        }
                    }
                    if(scenario=="cinemachine")Check(virtualCamera.Lens.FieldOfView==Get<float>(view,"targetFieldOfView") && camera.fieldOfView==67.125f,"FOV was applied to output camera rather than Cinemachine");
                    Call(f.input,"ProcessOKViewInput",false,false);Call(f.input,"ProcessOKViewInput",true,true);
                    Check(view.IsExiting,"Exit requires R2 or failed to toggle");
                }
                Call(view,"Tick",.05f,true);Check(view.IsPresenting,"Exit teleported instead of blending");
                Call(view,"Tick",1f,true);Call(f.arm,"UpdateMovement",.016f);Call(f.rig,"UpdateRig",.016f);
                Check(!view.IsPresenting && !f.coordinator.IsOccupied && (virtualCamera!=null?virtualCamera.Lens.FieldOfView:camera.fieldOfView)==original,"FOV/lease did not restore exactly");
                Check(f.state.Current==(FlexedFingers)3 && !Get<bool>(f.input,"waitForRelease"),"Exit did not restore coherent Exploration control");
                if(scenario=="controls")
                {
                    var starter=Get<StarterAssets.StarterAssetsInputs>(f.input,"starterInputs");
                    Check(starter.move==new Vector2(.5f,.7f) && starter.look==new Vector2(1f,2f),"Exit swallowed held movement/look input");
                }
                if(scenario=="compatibility")
                {
                    Set(f.input,"<IsArmModeActive>k__BackingField",true);Mask(f,29);Move(f,f.center);
                    var click=AssetDatabase.LoadAssetAtPath<Hand3DPointClickAction>(Hand3DPointPreparation.Folder+"/TestArmPointClick.asset");
                    var world=AssetDatabase.LoadAssetAtPath<Hand3DPointWorldAction>(Hand3DPointPreparation.Folder+"/TestArmPointWorld.asset");
                    Set(f.actions,"bindings",new[]{new Hand3DPoseActions.Binding{gesture=(FlexedFingers)29,actions=new Hand3DGestureAction[]{click,world}}});
                    var bell=MakeBell(f,f.center);Check(f.actions.TryExecute() && f.point.LastAccepted,"Point failed after leaving OK View");
                    Finish(f);bell.GetComponent<Collider>().enabled=false;Mask(f,3);Move(f,f.center);
                    var door=(DoorHandInteractable)typeof(Phase1Validation).GetMethod("Door",Flags).Invoke(null,new object[]{f.original,"After OK View door",f.center,.7f,false,true});
                    Call(f.door,"Tick",.02f);Check(f.coordinator.Owns(f.door),"GrabDoor failed after OK View");
                    f.coordinator.CancelSession();Call(f.rig,"UpdateRig",1f);door.transform.position+=Vector3.right*5f;
                    NewDocument(f,f.center,.7f);Move(f,f.center);Call(f.document,"Tick",.02f);
                    Check(((Hand3DDocumentInteractor)f.document).IsHolding,"GrabDocument failed after OK View");
                }
            }
            finally
            {
                view.StopImmediately();Object.DestroyImmediate(definition);
                if(f.coordinator.IsOccupied)f.coordinator.CancelSession();
                if(gameplayFixture!=null)foreach(var gameplay in gameplayFixture)gameplay.Dispose();
            }
        }
        static void BathtubPuzzle(bool saving)
        {
            var room=new GameObject("BathRoom_Room outside bathtub");var roomCollider=room.AddComponent<BoxCollider>();
            var root=new GameObject("BathroomBathtub");root.transform.localPosition=new Vector3(3,4,5);
            Func<string,GameObject> child=name=>{var go=new GameObject(name);go.transform.SetParent(root.transform,false);return go;};
            var plug=child("BathPlug").transform;plug.localPosition=new Vector3(4,1,5);
            var plugRenderer=plug.gameObject.AddComponent<MeshRenderer>();var plugPhysical=plug.gameObject.AddComponent<BoxCollider>();
            var plugReveal=plug.gameObject.AddComponent<Hand3DOKRevealable>();Set(plugReveal,"revealMode",Hand3DOKRevealable.RevealMode.RevealPermanent);
            Set(plugReveal,"renderers",new[]{plugRenderer});Set(plugReveal,"physicsVisibilityPolicy",Hand3DOKRevealable.PhysicsVisibilityPolicy.FollowVisibility);Set(plugReveal,"physicalColliders",new Collider[]{plugPhysical});Call(plugReveal,"RegisterRenderers");
            var water=child("Water_surface").transform;water.localPosition=new Vector3(6,2,7);water.localScale=new Vector3(2,3,4);
            var first=child("WaterStream").AddComponent<ParticleSystem>();var second=child("WaterStream (1)").AddComponent<ParticleSystem>();first.Play();second.Play();
            var body=root.AddComponent<BoxCollider>();var disabled=child("Initially disabled").AddComponent<BoxCollider>();disabled.enabled=false;
            var excluded=child("Explicit collider exception").AddComponent<BoxCollider>();
            var puzzle=root.AddComponent<BathtubPuzzleController>();Set(puzzle,"bathPlug",plug);Set(puzzle,"waterSurface",water);Set(puzzle,"firstWaterStream",first);Set(puzzle,"secondWaterStream",second);
            Set(puzzle,"plugTargetLocalY",.8f);Set(puzzle,"waterTargetLocalY",2.5f);Set(puzzle,"plugMoveDuration",1f);Set(puzzle,"waterRiseDuration",1f);Set(puzzle,"sinkDuration",1f);Set(puzzle,"finalMoveDuration",1f);Set(puzzle,"sinkDelay",.1f);Set(puzzle,"excludedColliders",new Collider[]{excluded});
            Call(puzzle,"Awake");Call(puzzle,"Start");int completions=0;puzzle.OnCompleted.AddListener(()=>completions++);
            int revealEvents=0;Get<UnityEngine.Events.UnityEvent>(plugReveal,"onRevealed").AddListener(()=>revealEvents++);
            Vector3 initialRoot=root.transform.localPosition,initialPlug=plug.localPosition,initialWater=water.localPosition,scale=water.localScale;
            var rotation=water.localRotation;SaveGameController save=null;GameObject saveOwner=null;string directory=null;
            try
            {
                if(saving)
                {
                    directory=Path.Combine(Directory.GetCurrentDirectory(),"BathtubSaveTest-"+RunId());
                    saveOwner=new GameObject("Isolated save fixture");save=saveOwner.AddComponent<SaveGameController>();
                    Set(save,"journalState",saveOwner.AddComponent<MapJournalState>());Set(save,"bellPuzzle",saveOwner.AddComponent<BellSequencePuzzle>());
                    var light=saveOwner.AddComponent<LightSwitchInteractable>();Set(light,"switchTransform",saveOwner.transform);Call(light,"Awake");Set(save,"studioSwitch",light);
                    Set(save,"bathtubPuzzle",puzzle);Set(save,"service",new SaveGameService(directory));Set(save,"sessionActive",true);Call(save,"Subscribe");
                    save.SaveNow();Check(!new SaveGameService(directory).Load().world.bathtubPuzzleCompleted,"Idle puzzle saved as completed");
                }
                puzzle.StartSequence();Call(puzzle,"Tick",.5f);Check(Mathf.Abs(plug.localPosition.y-.9f)<.0001f && plug.localPosition.x==initialPlug.x && plug.localPosition.z==initialPlug.z,"Plug did not move only local Y smoothly");
                puzzle.StartSequence();Call(puzzle,"Tick",0f);Check(Mathf.Abs(plug.localPosition.y-.9f)<.0001f,"Pause advanced sequence");Call(puzzle,"Tick",.5f);
                Check(plug.localPosition==new Vector3(4,.8f,5) && !first.isEmitting && second.isEmitting,"Plug completion did not stop only first stream");
                Call(puzzle,"Tick",.5f);Check(water.localPosition==new Vector3(6,2.25f,7) && water.localScale==scale && water.localRotation==rotation,"Water changed X/Z, scale or rotation");
                if(saving){save.SaveNow();Check(!new SaveGameService(directory).Load().world.bathtubPuzzleCompleted,"Intermediate animation was saved as completed");}
                Call(puzzle,"Tick",.5f);Check(water.localPosition==new Vector3(6,2.5f,7) && !second.isEmitting && body.enabled,"Water completion/stream/delay incorrect");
                Call(puzzle,"Tick",.05f);Check(body.enabled,"Colliders disabled before configured delay");Call(puzzle,"Tick",.05f);
                Check(!body.enabled && !disabled.enabled && excluded.enabled && roomCollider.enabled,"Sink collider scope/exclusion failed");
                Call(puzzle,"Tick",.5f);Check(root.transform.localPosition==new Vector3(3,3,5),"Sink changed axes other than Y");Call(puzzle,"Tick",.5f);
                Check(root.transform.localPosition==new Vector3(3,2,5),"Z moved before sink completed");Call(puzzle,"Tick",.5f);
                Check(root.transform.localPosition==new Vector3(3,2,3.5f),"Final move failed to hold Y and change only negative Z");Call(puzzle,"Tick",.5f);
                Check(puzzle.IsCompleted && completions==1 && root.transform.localPosition==new Vector3(3,2,2),"Completion state/event/final pose incorrect");
                puzzle.StartSequence();Call(puzzle,"Tick",10f);Check(completions==1,"Completed puzzle restarted");
                if(saving)
                {
                    Check(Get<bool>(save,"dirty"),"Puzzle completion did not request coalesced autosave");Call(save,"LateUpdate");
                    var loaded=new SaveGameService(directory).Load();Check(loaded.world.bathtubPuzzleCompleted && !Get<bool>(save,"dirty"),"Autosave did not persist completion");
                    string text=File.ReadAllText(new SaveGameService(directory).SavePath);
                    puzzle.RestoreCompletedState(loaded.world.bathtubPuzzleCompleted);Check(!Get<bool>(save,"dirty") && text==File.ReadAllText(new SaveGameService(directory).SavePath),"Silent restore triggered autosave");
                    var old=JsonUtility.FromJson<SaveGameData>("{\"version\":1,\"map\":{\"rooms\":[],\"discoveries\":[]},\"world\":{\"bellPuzzleSolved\":false,\"studioSwitchOn\":false}}");
                    Check(SaveGameService.Validate(old,out _) && !old.world.bathtubPuzzleCompleted,"Existing saves without bathtub flag became incompatible");
                }
                puzzle.RestoreCompletedState(true);puzzle.RestoreCompletedState(true);
                Check(plugReveal.IsPermanentlyResolved && !plugPhysical.enabled && revealEvents==0,"Completed restore replayed reveal or re-enabled plug physics");
                Check(root.transform.localPosition==new Vector3(3,2,2) && water.localPosition==new Vector3(6,2.5f,7) && plug.localPosition==new Vector3(4,.8f,5),"Restore rebased initial coordinates or missed final state");
                Check(!first.isPlaying && !second.isPlaying && first.particleCount==0 && second.particleCount==0 && completions==1,"Restore replayed particles/events");
                puzzle.RestoreCompletedState(false);Check(!puzzle.IsCompleted && root.transform.localPosition==initialRoot && plug.localPosition==initialPlug && water.localPosition==initialWater,"Initial state restore failed");
                Check(!plugReveal.IsPermanentlyResolved && !plugPhysical.enabled && revealEvents==0,"Initial restore did not silently rearm original OK reveal");
                Check(body.enabled && !disabled.enabled && excluded.enabled && first.isPlaying && second.isPlaying && water.localScale==scale && roomCollider.enabled,"New-game physics/streams/scales or external room changed");
            }
            finally
            {
                if(save!=null){Call(save,"OnDisable");Set(save,"sessionActive",false);}if(saveOwner!=null)Object.DestroyImmediate(saveOwner);
                Call(plugReveal,"OnDisable");Object.DestroyImmediate(root);Object.DestroyImmediate(room);
            }
        }
        static void OKReveal(string scenario)
        {
            var f=Create(true);
            var view=f.rig.gameObject.AddComponent<Hand3DOKView>();Call(view,"Awake");
            var camera=new GameObject("Reveal camera").AddComponent<Camera>();camera.transform.position=new Vector3(0,100,0);
            camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;camera.cullingMask=1<<29;
            camera.orthographic=true;camera.orthographicSize=1;camera.nearClipPlane=.1f;camera.farClipPlane=20;
            var data=camera.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();data.renderPostProcessing=false;
            Set(view,"worldCamera",camera);Set(view,"active",true);Set(view,"weight",1f);
            var anchor=new GameObject("OKOpeningAnchor").transform;anchor.SetParent(f.arm.Hand,false);
            anchor.position=f.arm.ArmCamera.ViewportToWorldPoint(new Vector3(.5f,.5f,.5f));Set(view,"okOpeningAnchor",anchor);
            var reveal=f.rig.gameObject.AddComponent<Hand3DOKReveal>();Set(reveal,"okView",view);Set(reveal,"worldCamera",camera);Set(reveal,"input",f.input);
            Set(reveal,"apertureRadii",new Vector2(.12f,.09f));
            Set(f.input,"initialized",true);var player=Get<UnityEngine.InputSystem.PlayerInput>(f.input,"playerInput");Set(player,"m_InputActive",true);
            var registry=(System.Collections.IList)typeof(Hand3DOKReveal).GetField("Active",Flags).GetValue(null);registry.Add(reveal);
            var quad=GameObject.CreatePrimitive(PrimitiveType.Quad);quad.name="Hidden drawing";quad.layer=29;quad.transform.position=camera.transform.position+Vector3.forward*3;quad.transform.localScale=Vector3.one*6;
            var renderer=quad.GetComponent<Renderer>();var material=new Material(Shader.Find("Universal Render Pipeline/Unlit"));material.SetColor("_BaseColor",Color.red);renderer.sharedMaterial=material;
            var content=quad.AddComponent<Hand3DOKRevealable>();Set(content,"renderers",new[]{renderer,renderer});Call(content,"RegisterRenderers");
            RenderTexture texture=null;Texture2D pixels=null;
            try
            {
                Check(content.RendererCount==1 && renderer.forceRenderingOff,"Content was not hidden or was registered twice");
                Check(renderer.sharedMaterial==material,"Reveal replaced source material");
                Check(reveal.TryGetAperture(camera,out Vector2 center,out Vector2 x,out Vector2 y),"Active aperture was rejected");
                if(scenario.StartsWith("tmp_"))
                { Call(content,"OnDisable");quad.SetActive(false);TMPReveal(f,view,reveal,camera,scenario);return; }
                if(scenario.StartsWith("diagnostic_"))
                {
                    if(scenario.EndsWith("perspective")){camera.orthographic=false;camera.fieldOfView=60f;}
                    Call(content,"OnDisable");Object.DestroyImmediate(quad.GetComponent<Collider>());
                    quad.transform.localScale=new Vector3(.092545964f,.010901919f,.092545964f);quad.transform.rotation=Quaternion.Euler(0,90,0);
                    quad.transform.position=camera.transform.position+new Vector3(.07f,.035f,3);
                    var solid=quad.AddComponent<CapsuleCollider>();solid.radius=.5f;solid.height=2;
                    var child=new GameObject("Small observation capsule");child.transform.SetParent(quad.transform,false);
                    var trigger=child.AddComponent<CapsuleCollider>();trigger.radius=.5f;trigger.height=2;trigger.isTrigger=true;
                    bool hiding=scenario.EndsWith("hide");
                    Set(content,"revealMode",hiding?Hand3DOKRevealable.RevealMode.HidePermanent:Hand3DOKRevealable.RevealMode.RevealPermanent);
                    Set(content,"physicsVisibilityPolicy",Hand3DOKRevealable.PhysicsVisibilityPolicy.FollowVisibility);
                    Set(content,"physicalColliders",new Collider[]{solid});
                    Set(content,"observationSurfaces",new[]{new Hand3DOKRevealable.ObservationSurface{renderer=renderer,collider=trigger}});
                    Set(content,"debugObservation",true);Call(content,"RegisterRenderers");
                    Call(reveal,"UpdateObservation",.25f);
                    Check(content.ObservationProgress==.25f && trigger.enabled && trigger.isTrigger,"Small nonuniform capsule trigger failed to accumulate observation");
                    Check(content.ObservationDebugSummary.Contains("center ray attempted=True") && content.DebugObservationTarget==trigger,"Centre ray diagnostic missing");
                    var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.name="Diagnostic wall";wall.transform.position=camera.transform.position+Vector3.forward*1.5f;wall.transform.localScale=new Vector3(10,10,.1f);
                    Call(reveal,"UpdateObservation",1f);Check(content.ObservationProgress==0f && !content.IsPermanentlyResolved && content.DebugObservationBlocker==wall.GetComponent<Collider>(),"Small object wall rejection was not diagnosed");
                    Check(content.ObservationDebugSummary.Contains("Obstacle"),"Blocker reason overwritten by sampled ray misses");Object.DestroyImmediate(wall);
                    if(scenario=="diagnostic_filters")
                    {
                        trigger.enabled=false;Call(reveal,"UpdateObservation",.25f);Check(content.ObservationDebugSummary.Contains("collider disabled"),"Disabled trigger rejection missing");trigger.enabled=true;
                        renderer.enabled=false;Call(reveal,"UpdateObservation",.25f);Check(content.ObservationDebugSummary.Contains("renderer disabled/inactive"),"Disabled renderer rejection missing");renderer.enabled=true;
                        int mask=camera.cullingMask;camera.cullingMask=0;Call(reveal,"UpdateObservation",.25f);Check(content.ObservationDebugSummary.Contains("layer excluded"),"Camera mask rejection missing");camera.cullingMask=mask;
                        material.renderQueue=3000;Call(reveal,"UpdateObservation",.25f);Check(content.ObservationDebugSummary.Contains("material incompatible"),"Material rejection missing");material.renderQueue=2000;
                        Set(view,"active",false);Call(reveal,"UpdateObservation",.25f);Check(content.ObservationDebugSummary.Contains("visor not active"),"Inactive visor rejection missing");Set(view,"active",true);
                        Set(view,"okOpeningAnchor",null);Call(reveal,"UpdateObservation",.25f);Check(content.ObservationDebugSummary.Contains("Missing OKOpeningAnchor"),"Missing anchor rejection missing");Set(view,"okOpeningAnchor",anchor);
                        Set(player,"m_InputActive",false);Call(reveal,"UpdateObservation",1f);Check(content.ObservationDebugSummary.Contains("suspended"),"Pause/map suspension diagnostic missing");Set(player,"m_InputActive",true);
                    }
                    Call(reveal,"UpdateObservation",.25f);Check(content.ObservationProgress==.25f,"Observation did not resume after diagnostic rejection");
                    Check(content.DebugObservationBlocker==null,"Successful observation retained a stale blocker reference");
                    content.RestorePermanentState(false);Set(content,"debugObservation",false);Call(reveal,"UpdateObservation",.25f);
                    Check(content.ObservationProgress==.25f && content.ObservationDebugSummary.Contains("disabled"),"Disabling diagnostics changed observation");
                    Call(reveal,"UpdateObservation",.25f);Check(content.IsPermanentlyResolved && solid.enabled==!hiding,"Capsule observation did not resolve with original collision policy");
                    return;
                }
                if(scenario.StartsWith("physics_"))
                {
                    Call(content,"OnDisable");Object.DestroyImmediate(quad.GetComponent<Collider>());
                    var trigger=quad.AddComponent<BoxCollider>();trigger.size=new Vector3(1,1,.01f);trigger.isTrigger=true;
                    Func<string,BoxCollider> make=name=>{var child=new GameObject(name);child.transform.SetParent(quad.transform,false);return child.AddComponent<BoxCollider>();};
                    var physical=make("Physical A");physical.size=new Vector3(1,1,.1f);
                    var physicalB=make("Physical B");physicalB.size=new Vector3(.5f,.5f,.1f);
                    var initiallyDisabled=make("Intentionally disabled");initiallyDisabled.enabled=false;
                    var unlisted=make("Unlisted collider");unlisted.transform.localPosition=Vector3.right*10;
                    bool hiding=scenario=="physics_hide";
                    var mode=hiding?Hand3DOKRevealable.RevealMode.HidePermanent:scenario=="physics_while"?Hand3DOKRevealable.RevealMode.WhileViewing:Hand3DOKRevealable.RevealMode.RevealPermanent;
                    Set(content,"revealMode",mode);
                    Set(content,"physicsVisibilityPolicy",scenario=="physics_keep"?Hand3DOKRevealable.PhysicsVisibilityPolicy.KeepOriginal:Hand3DOKRevealable.PhysicsVisibilityPolicy.FollowVisibility);
                    Set(content,"physicalColliders",scenario=="physics_conflict"?new Collider[]{physical,physicalB,initiallyDisabled,physical,trigger}:new Collider[]{physical,physicalB,initiallyDisabled,physical});
                    Set(content,"observationSurfaces",new[]{new Hand3DOKRevealable.ObservationSurface{renderer=renderer,collider=trigger}});
                    var logs=new List<string>();Application.LogCallback capture=(message,stack,type)=>{if(type==LogType.Warning)logs.Add(message);};Application.logMessageReceived+=capture;
                    try{Call(content,"RegisterRenderers");}finally{Application.logMessageReceived-=capture;}
                    bool keep=scenario=="physics_keep";
                    Check(physical.enabled==(hiding||keep) && physicalB.enabled==(hiding||keep) && !initiallyDisabled.enabled,"Initial physical visibility policy failed");
                    Check(trigger.enabled && trigger.isTrigger && unlisted.enabled,"Observation trigger or unlisted collider was changed");
                    if(scenario=="physics_conflict")Check(content.HasObservationColliderConflict && logs.Any(m=>m.Contains("Observation Surfaces")),"Collider conflict was not diagnosed");
                    Physics.SyncTransforms();
                    Ray ray=camera.ViewportPointToRay(new Vector3(.5f,.5f,0));
                    if(!hiding && !keep)Check(!Physics.Raycast(ray,10,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore),"Invisible physical object still blocked a solid ray");
                    int events=0;Get<UnityEngine.Events.UnityEvent>(content,hiding?"onHidden":"onRevealed").AddListener(()=>{events++;Check(physical.enabled==(!hiding||keep),"Event ran before physical visibility was applied");});
                    var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.transform.position=camera.transform.position+Vector3.forward*1.5f;wall.transform.localScale=new Vector3(10,10,.1f);
                    Call(reveal,"UpdateObservation",1f);Check(!content.IsPermanentlyResolved,"Separate observation trigger ignored external wall");
                    if(hiding||keep)
                    {
                        wall.transform.position=camera.transform.position+Vector3.forward*2.8f;wall.transform.localScale=new Vector3(10,10,.01f);
                        Call(reveal,"UpdateObservation",1f);Check(!content.IsPermanentlyResolved,"Ignoring own hull skipped an external wall before observation surface");
                    }
                    Object.DestroyImmediate(wall);
                    Call(reveal,"UpdateObservation",.5f);
                    if(mode==Hand3DOKRevealable.RevealMode.WhileViewing)
                    {
                        Check(!content.IsPermanentlyResolved && !physical.enabled && !physicalB.enabled,"WhileViewing enabled solid collisions");
                        Set(view,"active",false);Call(reveal,"UpdateObservation",1f);Set(view,"active",true);Call(reveal,"UpdateObservation",1f);Check(!physical.enabled,"Visor transition changed WhileViewing physics");
                    }
                    else
                    {
                        Check(content.IsPermanentlyResolved && events==1,"Observation failed with separated physical colliders");
                        Check(physical.enabled==(!hiding||keep) && physicalB.enabled==(!hiding||keep) && !initiallyDisabled.enabled,"Resolved collision visibility failed");
                        content.RestorePermanentState(false);Check(physical.enabled==(hiding||keep),"Restoring unresolved state did not update physics");
                        content.RestorePermanentState(true);Check(physical.enabled==(!hiding||keep) && events==1,"Restoring resolved state repeated event or lost physics");
                    }
                    Call(content,"OnDisable");Check(physical.enabled && physicalB.enabled && !initiallyDisabled.enabled && trigger.enabled,"Technical collider state restore failed");
                    Call(content,"RegisterRenderers");Check(physical.enabled==(keep || (mode==Hand3DOKRevealable.RevealMode.RevealPermanent && content.IsPermanentlyResolved)) && !initiallyDisabled.enabled,"Reactivation lost permanent collision state");
                    if(scenario=="physics_conflict")
                    {
                        content.RestorePermanentState(false);Check(!physical.enabled,"Reverse-order conflict fixture did not hide physical collider");
                        var originalScene=quad.scene;var otherScene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
                        var wrongScene=new GameObject("Other scene observation owner").AddComponent<Hand3DOKRevealable>();SceneManager.MoveGameObjectToScene(wrongScene.gameObject,otherScene);
                        Set(wrongScene,"observationSurfaces",new[]{new Hand3DOKRevealable.ObservationSurface{renderer=renderer,collider=physical}});
                        try{Call(wrongScene,"RegisterRenderers");Check(!physical.enabled,"Cross-scene observation reference changed physical collider state");}
                        finally{Call(wrongScene,"OnDisable");Object.DestroyImmediate(wrongScene.gameObject);SceneManager.SetActiveScene(originalScene);EditorSceneManager.CloseScene(otherScene,true);}
                        var other=new GameObject("Late observation owner").AddComponent<Hand3DOKRevealable>();
                        Set(other,"observationSurfaces",new[]{new Hand3DOKRevealable.ObservationSurface{renderer=renderer,collider=physical}});
                        try
                        {
                            Call(other,"RegisterRenderers");Check(physical.enabled,"Late observation registration did not protect its collider");
                            content.RestorePermanentState(false);Check(physical.enabled,"An existing physical owner disabled another observation surface");
                        }
                        finally{Call(other,"OnDisable");Object.DestroyImmediate(other.gameObject);}
                    }
                    return;
                }
                if(scenario.StartsWith("extra_"))
                {
                    Set(content,"revealMode",Hand3DOKRevealable.RevealMode.RevealPermanent);content.RestorePermanentState(false);
                    Call(reveal,"UpdateObservation",1f);Check(!content.IsPermanentlyResolved,"Missing observation surfaces resolved an object");
                    Set(content,"observationSurfaces",new[]{new Hand3DOKRevealable.ObservationSurface{renderer=renderer,collider=quad.GetComponent<Collider>()}});
                    if(scenario=="extra_geometry")
                    {
                        var filter=quad.GetComponent<MeshFilter>();var collider=quad.GetComponent<MeshCollider>();var original=filter.sharedMesh;
                        var ring=new Mesh();ring.vertices=new[]{new Vector3(-1,-1,0),new Vector3(-1,1,0),new Vector3(1,1,0),new Vector3(1,-1,0),new Vector3(-.5f,-.5f,0),new Vector3(-.5f,.5f,0),new Vector3(.5f,.5f,0),new Vector3(.5f,-.5f,0)};
                        var triangles=new List<int>();for(int i=0;i<4;i++){int n=(i+1)%4;triangles.AddRange(new[]{i,n,4+n,i,4+n,4+i});}ring.triangles=triangles.ToArray();ring.RecalculateBounds();
                        try
                        {
                            filter.sharedMesh=ring;collider.sharedMesh=ring;Call(reveal,"UpdateObservation",1f);
                            Check(!content.IsPermanentlyResolved && content.ObservationProgress==0f,"Empty mesh hole was accepted using bounds instead of surface");
                            filter.sharedMesh=original;collider.sharedMesh=original;renderer.enabled=false;Call(reveal,"UpdateObservation",1f);
                            Check(!content.IsPermanentlyResolved,"Disabled renderer accumulated observation");renderer.enabled=true;
                            var unsupported=new Material(material);unsupported.renderQueue=3000;renderer.sharedMaterial=unsupported;
                            try{Call(reveal,"UpdateObservation",1f);Check(!content.IsPermanentlyResolved,"Unsupported invisible material resolved");}finally{renderer.sharedMaterial=material;Object.DestroyImmediate(unsupported);}
                            Call(reveal,"UpdateObservation",.5f);Check(content.IsPermanentlyResolved,"Restored valid geometry did not resolve");
                        }
                        finally{filter.sharedMesh=original;collider.sharedMesh=original;Object.DestroyImmediate(ring);}
                    }
                    else
                    {
                        var hidden=GameObject.CreatePrimitive(PrimitiveType.Cube);hidden.layer=29;hidden.transform.position=camera.transform.position+Vector3.forward*4;
                        var hiddenRenderer=hidden.GetComponent<Renderer>();hiddenRenderer.sharedMaterial=material;
                        var hide=hidden.AddComponent<Hand3DOKRevealable>();Set(hide,"revealMode",Hand3DOKRevealable.RevealMode.HidePermanent);Set(hide,"renderers",new[]{hiddenRenderer});Set(hide,"observationSurfaces",new[]{new Hand3DOKRevealable.ObservationSurface{renderer=hiddenRenderer,collider=hidden.GetComponent<Collider>()}});Call(hide,"RegisterRenderers");
                        var temporary=GameObject.CreatePrimitive(PrimitiveType.Cube);temporary.layer=29;temporary.transform.position=camera.transform.position+Vector3.forward*6;
                        var temporaryRenderer=temporary.GetComponent<Renderer>();temporaryRenderer.sharedMaterial=material;var whileViewing=temporary.AddComponent<Hand3DOKRevealable>();Set(whileViewing,"renderers",new[]{temporaryRenderer});Call(whileViewing,"RegisterRenderers");
                        int eventCount=0;Get<UnityEngine.Events.UnityEvent>(content,"onRevealed").AddListener(()=>eventCount++);Get<UnityEngine.Events.UnityEvent>(hide,"onHidden").AddListener(()=>eventCount++);
                        try
                        {
                            Call(reveal,"UpdateObservation",.5f);Check(content.IsPermanentlyResolved && !hide.IsPermanentlyResolved,"Mixed modes ignored their independent visibility");
                            quad.transform.position+=Vector3.right*100;Call(reveal,"UpdateObservation",.5f);
                            Check(hide.IsPermanentlyResolved && hiddenRenderer.forceRenderingOff && !renderer.forceRenderingOff,"Mixed permanent states interfered");
                            Check(!whileViewing.IsPermanentlyResolved && temporaryRenderer.forceRenderingOff && eventCount==2,"WhileViewing or events changed in mixed scene");
                        }
                        finally{Call(hide,"OnDisable");Call(whileViewing,"OnDisable");Object.DestroyImmediate(hidden);Object.DestroyImmediate(temporary);}
                    }
                    return;
                }
                if(scenario.StartsWith("permanent_"))
                {
                    bool hiding=scenario=="permanent_hide";
                    Set(content,"revealMode",hiding?Hand3DOKRevealable.RevealMode.HidePermanent:Hand3DOKRevealable.RevealMode.RevealPermanent);
                    Set(content,"observationSurfaces",new[]{new Hand3DOKRevealable.ObservationSurface{renderer=renderer,collider=quad.GetComponent<Collider>()}});
                    int revealed=0,hidden=0;Get<UnityEngine.Events.UnityEvent>(content,"onRevealed").AddListener(()=>revealed++);Get<UnityEngine.Events.UnityEvent>(content,"onHidden").AddListener(()=>hidden++);
                    content.RestorePermanentState(false);Check(renderer.forceRenderingOff==!hiding && !content.IsPermanentlyResolved,"Permanent mode initial visibility incorrect");
                    Call(reveal,"UpdateObservation",.25f);Check(content.ObservationProgress==.25f && !content.IsPermanentlyResolved,"Valid observation did not accumulate");
                    var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.transform.position=camera.transform.position+Vector3.forward*2;wall.transform.localScale=new Vector3(10,10,.1f);
                    Call(reveal,"UpdateObservation",1f);Check(!content.IsPermanentlyResolved && content.ObservationProgress==0f,"Occluded object accumulated time");Object.DestroyImmediate(wall);
                    Call(reveal,"UpdateObservation",.25f);Set(f.input,"applicationPaused",true);Call(reveal,"UpdateObservation",1f);Check(content.ObservationProgress==.25f,"Pause accumulated/reset progress");Set(f.input,"applicationPaused",false);
                    Set(player,"m_InputActive",false);Call(reveal,"UpdateObservation",1f);Check(content.ObservationProgress==.25f,"Map accumulated/reset progress");Set(player,"m_InputActive",true);
                    Set(view,"active",false);Call(reveal,"UpdateObservation",1f);Check(content.ObservationProgress==0f,"Leaving visor did not reset continuous observation");Set(view,"active",true);
                    quad.transform.position+=Vector3.right*100;Call(reveal,"UpdateObservation",1f);Check(!content.IsPermanentlyResolved && content.ObservationProgress==0f,"Object outside opening resolved");quad.transform.position-=Vector3.right*100;
                    Call(reveal,"UpdateObservation",.25f);Call(reveal,"UpdateObservation",.25f);
                    Check(content.IsPermanentlyResolved && renderer.forceRenderingOff==hiding,"Permanent resolution visibility incorrect");
                    Check(revealed==(hiding?0:1) && hidden==(hiding?1:0),"Resolution event incorrect");
                    for(int i=0;i<3;i++){Set(view,"active",false);Call(reveal,"UpdateObservation",1f);Set(view,"active",true);Call(reveal,"UpdateObservation",1f);}
                    Check(renderer.forceRenderingOff==hiding && revealed+hidden==1,"Visor transition repeated an event or reverted permanent state");
                    Check(quad.GetComponent<Collider>().enabled && renderer.enabled,"Resolution changed gameplay collider or renderer.enabled");
                    Call(content,"OnDisable");Check(!renderer.forceRenderingOff && content.IsPermanentlyResolved,"Technical restore lost gameplay state or original visibility");Call(content,"RegisterRenderers");
                    Check(renderer.forceRenderingOff==hiding && content.IsPermanentlyResolved,"Reactivation lost permanent state");
                    content.RestorePermanentState(false);Check(!content.IsPermanentlyResolved && renderer.forceRenderingOff==!hiding,"State restoration failed");content.RestorePermanentState(true);Check(revealed+hidden==1,"Restoring saved state replayed events");
                    var fresh=new GameObject("Fresh session state");var freshRenderer=fresh.AddComponent<MeshRenderer>();freshRenderer.sharedMaterial=material;
                    var freshContent=fresh.AddComponent<Hand3DOKRevealable>();Set(freshContent,"revealMode",hiding?Hand3DOKRevealable.RevealMode.HidePermanent:Hand3DOKRevealable.RevealMode.RevealPermanent);Set(freshContent,"renderers",new[]{freshRenderer});Call(freshContent,"RegisterRenderers");
                    Check(!freshContent.IsPermanentlyResolved && freshRenderer.forceRenderingOff==!hiding,"Fresh component inherited a previous session state");Call(freshContent,"OnDisable");Object.DestroyImmediate(fresh);
                    return;
                }
                if(scenario=="state")
                {
                    Set(view,"active",false);Check(!reveal.TryGetAperture(camera,out _,out _,out _),"Exploration revealed content");
                    Set(view,"active",true);Set(view,"weight",.5f);Check(!reveal.TryGetAperture(camera,out _,out _,out _),"Entry revealed content before final opening");
                    Set(view,"weight",1f);Set(view,"exiting",true);Check(!reveal.TryGetAperture(camera,out _,out _,out _),"Exit did not hide content");Set(view,"exiting",false);
                    Set(f.input,"applicationPaused",true);Check(!reveal.TryGetAperture(camera,out _,out _,out _),"Pause revealed content");Set(f.input,"applicationPaused",false);
                    Set(player,"m_InputActive",false);Check(!reveal.TryGetAperture(camera,out _,out _,out _),"Map/inactive input revealed content");Set(player,"m_InputActive",true);
                    Check(reveal.TryGetAperture(camera,out _,out _,out _),"Resume did not restore reveal");
                    var other=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);var otherCamera=new GameObject("Other camera").AddComponent<Camera>();SceneManager.MoveGameObjectToScene(otherCamera.gameObject,other);
                    Check(!reveal.TryGetAperture(otherCamera,out _,out _,out _),"Other additive scene used reveal");return;
                }
                if(scenario=="multiple")
                {
                    var second=GameObject.CreatePrimitive(PrimitiveType.Cube);second.layer=29;
                    var secondRenderer=second.GetComponent<Renderer>();secondRenderer.sharedMaterial=material;
                    var secondContent=second.AddComponent<Hand3DOKRevealable>();Set(secondContent,"renderers",new[]{secondRenderer});Call(secondContent,"RegisterRenderers");
                    var drawType=typeof(Hand3DOKRevealable).GetNestedType("Draw",Flags);
                    var draws=(System.Collections.IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(drawType));
                    var collect=typeof(Hand3DOKRevealable).GetMethod("Collect",Flags);
                    try
                    {
                        collect.Invoke(null,new object[]{camera,draws});Check(draws.Count==2,"Multiple revealables were not collected");
                        second.SetActive(false);collect.Invoke(null,new object[]{camera,draws});Check(draws.Count==1,"Disabled object remained drawable");
                        second.SetActive(true);collect.Invoke(null,new object[]{camera,draws});Check(draws.Count==2,"Reactivated object was lost");
                        Object.DestroyImmediate(second);collect.Invoke(null,new object[]{camera,draws});Check(draws.Count==1,"Destroyed object remained drawable");
                    }
                    finally { if(secondContent!=null)Call(secondContent,"OnDisable"); }
                    return;
                }
                if(scenario=="projection")
                {
                    var image=Get<UnityEngine.UI.RawImage>(f.original,"armImage");image.uvRect=new Rect(.1f,.05f,.8f,.9f);Canvas.ForceUpdateCanvases();
                    foreach(float aspect in new[]{4f/3f,16f/9f,21f/9f})
                    {
                        f.arm.ArmCamera.aspect=aspect;
                        Check(reveal.TryGetAperture(camera,out center,out x,out y),"Aspect/UV projection failed");
                        Check(view.TryGetCalibrationProjection(out Vector2 screen,out _,out _) && Vector2.Distance(center,(Vector2)camera.ScreenToViewportPoint(screen))<.0001f,"Aperture ignored actual arm projection");
                        camera.transform.Rotate(0,15,0);Check(reveal.TryGetAperture(camera,out Vector2 rotated,out _,out _) && Vector2.Distance(center,rotated)<.0001f,"World rotation moved aperture");
                    }
                    return;
                }
                if(scenario=="restoration")
                {
                    for(int i=0;i<5;i++){Call(content,"OnDisable");Check(!renderer.forceRenderingOff,"Visibility was not restored");Call(content,"RegisterRenderers");Check(content.RendererCount==1 && renderer.forceRenderingOff,"Repeated enabling leaked state");}
                    Call(content,"OnDisable");renderer.forceRenderingOff=true;Call(content,"RegisterRenderers");Call(content,"OnDisable");Check(renderer.forceRenderingOff,"Original hidden state was lost");return;
                }
                int width=scenario=="render_wide"?192:96,height=128;
                texture=new RenderTexture(width,height,24);texture.Create();camera.targetTexture=texture;
                var display=new GameObject("World display",typeof(RectTransform),typeof(CanvasRenderer),typeof(UnityEngine.UI.RawImage)).GetComponent<UnityEngine.UI.RawImage>();
                var armImage=Get<UnityEngine.UI.RawImage>(f.original,"armImage");display.transform.SetParent(armImage.transform.parent,false);
                display.rectTransform.anchorMin=Vector2.zero;display.rectTransform.anchorMax=Vector2.one;display.rectTransform.offsetMin=display.rectTransform.offsetMax=Vector2.zero;display.texture=texture;
                Set(reveal,"worldDisplay",display);Canvas.ForceUpdateCanvases();
                var rendererData=AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.UniversalRendererData>("Assets/Settings/PC_Renderer.asset");
                var feature=ScriptableObject.CreateInstance<Hand3DOKRevealFeature>();feature.Create();rendererData.rendererFeatures.Add(feature);rendererData.SetDirty();
                try
                {
                    pixels=new Texture2D(width,height,TextureFormat.RGBA32,false,true);
                    Func<Color> render=()=>
                    {
                        UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(camera,new UnityEngine.Rendering.Universal.UniversalRenderPipeline.SingleCameraRequest{destination=texture});
                        var previous=RenderTexture.active;RenderTexture.active=texture;pixels.ReadPixels(new Rect(0,0,width,height),0,0);pixels.Apply();RenderTexture.active=previous;
                        return pixels.GetPixel(width/2,height/2);
                    };
                    Set(view,"active",false);Color normal=render();Check(normal.r<.1f,"Content visible outside OK View");Set(view,"active",true);
                    Color seen=render();Check(seen.r>.7f && seen.g<.1f,"Original hidden material not revealed at aperture centre: "+seen);
                    Check(pixels.GetPixel(2,2).r<.1f,"Content escaped aperture");
                    Check(reveal.TryGetAperture(camera,out Vector2 maskCenter,out Vector2 maskX,out _),"Rendered aperture unavailable");
                    int insideX=Mathf.RoundToInt((maskCenter.x+maskX.x*.5f)*width),outsideX=Mathf.RoundToInt((maskCenter.x+maskX.x*1.3f)*width);
                    Check(pixels.GetPixel(insideX,height/2).r>.7f && pixels.GetPixel(outsideX,height/2).r<.1f,"Ellipse boundary did not clip the original geometry");
                    Vector3 objectPosition=quad.transform.position;camera.transform.Rotate(0,65,0);
                    Check(render().r<.1f && quad.transform.position==objectPosition,"Reveal followed the camera instead of remaining in the world");
                    camera.transform.rotation=Quaternion.identity;Check(render().r>.7f,"Camera return lost the world object");
                    Set(f.input,"applicationPaused",true);Check(render().r<.1f,"Paused rendering retained the reveal");Set(f.input,"applicationPaused",false);
                    Set(player,"m_InputActive",false);Check(render().r<.1f,"Inactive map input retained the reveal");Set(player,"m_InputActive",true);Check(render().r>.7f,"Resumed rendering lost the reveal");
                    var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.layer=29;wall.transform.position=camera.transform.position+Vector3.forward*2;wall.transform.localScale=new Vector3(.2f,.2f,.1f);
                    var wallMaterial=new Material(Shader.Find("Universal Render Pipeline/Unlit"));wallMaterial.SetColor("_BaseColor",Color.blue);wall.GetComponent<Renderer>().sharedMaterial=wallMaterial;
                    try{Color blocked=render();Check(blocked.r<.1f && blocked.b>.7f,"Reveal drew through an opaque wall: "+blocked);}finally{Object.DestroyImmediate(wall);Object.DestroyImmediate(wallMaterial);}
                    quad.transform.position+=Vector3.right*10;Check(render().r<.1f,"Out-of-aperture content remained visible");quad.transform.position-=Vector3.right*10;
                    for(int i=0;i<3;i++){Set(view,"active",false);Check(render().r<.1f,"Exit retained hidden content");Set(view,"active",true);Check(render().r>.7f,"Reentry failed");}
                    Set(content,"revealMode",Hand3DOKRevealable.RevealMode.RevealPermanent);
                    Set(content,"observationSurfaces",new[]{new Hand3DOKRevealable.ObservationSurface{renderer=renderer,collider=quad.GetComponent<Collider>()}});
                    content.RestorePermanentState(false);Call(reveal,"UpdateObservation",.5f);Check(content.IsPermanentlyResolved,"GPU fixture did not resolve reveal");
                    Set(view,"active",false);Check(render().r>.7f && pixels.GetPixel(2,2).r>.7f,"Permanent reveal was still restricted to aperture");
                    Set(content,"revealMode",Hand3DOKRevealable.RevealMode.HidePermanent);content.RestorePermanentState(false);
                    Check(render().r>.7f,"HidePermanent did not start normally visible");Set(view,"active",true);Call(reveal,"UpdateObservation",.5f);
                    Check(content.IsPermanentlyResolved && render().r<.1f,"Permanent hidden content was still rendered inside aperture");
                    Set(view,"active",false);Check(render().r<.1f,"Permanent hide reappeared on exit");Set(view,"active",true);Check(render().r<.1f,"Permanent hide reappeared on reentry");
                }
                finally{rendererData.rendererFeatures.Remove(feature);rendererData.SetDirty();feature.Dispose();Object.DestroyImmediate(feature);}
            }
            finally
            {
                registry.Remove(reveal);Call(content,"OnDisable");Set(view,"active",false);Set(f.input,"initialized",false);
                if(pixels!=null)Object.DestroyImmediate(pixels);if(texture!=null){texture.Release();Object.DestroyImmediate(texture);}Object.DestroyImmediate(material);
            }
        }
        static void TMPReveal(Fixture f,Hand3DOKView view,Hand3DOKReveal observer,Camera camera,string scenario)
        {
            string shaderName=scenario=="tmp_standard"?"TextMeshPro/Distance Field":scenario=="tmp_mobile"?"TextMeshPro/Mobile/Distance Field":scenario=="tmp_ssd"?"TextMeshPro/Distance Field SSD":"TextMeshPro/Mobile/Distance Field SSD";
            var text=new GameObject("HiddenFrameText",typeof(RectTransform),typeof(TMPro.TextMeshPro)).GetComponent<TMPro.TextMeshPro>();text.gameObject.layer=29;
            text.transform.position=camera.transform.position+Vector3.forward*3;text.font=AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>(scenario=="tmp_standard"?"Assets/Fonts/GrapeSoda SDF.asset":"Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            var preset=new Material(text.fontSharedMaterial){shader=Shader.Find(shaderName)};preset.SetColor("_FaceColor",new Color(.1f,.7f,1,.55f));preset.SetColor("_OutlineColor",new Color(.8f,.1f,.1f,.8f));preset.SetFloat("_OutlineWidth",.15f);preset.EnableKeyword("OUTLINE_ON");
            text.fontSharedMaterial=preset;text.fontSize=10;text.color=new Color(.8f,.9f,.6f,.75f);text.text="MMMMMMMM";text.alignment=TMPro.TextAlignmentOptions.Center;text.textWrappingMode=TMPro.TextWrappingModes.NoWrap;text.rectTransform.sizeDelta=new Vector2(10,2);text.ForceMeshUpdate(true,true);
            var renderer=text.GetComponent<MeshRenderer>();var collider=text.gameObject.AddComponent<BoxCollider>();collider.size=new Vector3(4,1,.02f);collider.isTrigger=true;
            var feature=ScriptableObject.CreateInstance<Hand3DOKRevealFeature>();feature.Create();var rendererData=AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.UniversalRendererData>("Assets/Settings/PC_Renderer.asset");
            // The user's renderer may already have the manually installed feature.
            // Two opaque composites look identical, but would double transparent text alpha.
            var existingFeatures=rendererData.rendererFeatures.OfType<Hand3DOKRevealFeature>().Where(item=>item.isActive).ToArray();
            foreach(var existing in existingFeatures)existing.SetActive(false);
            rendererData.rendererFeatures.Add(feature);rendererData.SetDirty();
            var texture=new RenderTexture(256,128,24);texture.Create();camera.targetTexture=texture;
            var armImage=Get<UnityEngine.UI.RawImage>(f.original,"armImage");var display=new GameObject("TMP world display",typeof(RectTransform),typeof(CanvasRenderer),typeof(UnityEngine.UI.RawImage)).GetComponent<UnityEngine.UI.RawImage>();display.transform.SetParent(armImage.transform.parent,false);display.rectTransform.anchorMin=Vector2.zero;display.rectTransform.anchorMax=Vector2.one;display.rectTransform.offsetMin=display.rectTransform.offsetMax=Vector2.zero;display.texture=texture;Set(observer,"worldDisplay",display);Canvas.ForceUpdateCanvases();
            var pixels=new Texture2D(256,128,TextureFormat.RGBA32,false,true);
            Func<Color[]> render=()=>
            {
                UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(camera,new UnityEngine.Rendering.Universal.UniversalRenderPipeline.SingleCameraRequest{destination=texture});
                var previous=RenderTexture.active;RenderTexture.active=texture;pixels.ReadPixels(new Rect(0,0,256,128),0,0);pixels.Apply();RenderTexture.active=previous;return pixels.GetPixels();
            };
            Hand3DOKRevealable content=null;string materialBefore=EditorJsonUtility.ToJson(preset);var font=text.font;Color vertexColor=text.color;
            try
            {
                render();var native=render();Check(native.Count(c=>c.r+c.g+c.b>.04f)>10,"Native TMP fixture produced no visible glyphs: "+shaderName);
                content=text.gameObject.AddComponent<Hand3DOKRevealable>();Set(content,"renderers",new Renderer[]{renderer});Set(content,"observationSurfaces",new[]{new Hand3DOKRevealable.ObservationSurface{renderer=renderer,collider=collider}});Call(content,"RegisterRenderers");
                Set(view,"active",false);Check(render().All(c=>c.r+c.g+c.b<.02f),"Hidden TMP leaked outside OK View");Set(view,"active",true);
                var masked=render();Check(observer.TryGetAperture(camera,out Vector2 center,out Vector2 x,out Vector2 y),"TMP aperture unavailable");
                int inside=0,outsideNative=0,maxIndex=0;float error=0f;bool outsideClean=true;float det=x.x*y.y-x.y*y.x;
                for(int row=0;row<128;row++)for(int col=0;col<256;col++)
                {
                    int i=row*256+col;Vector2 d=new Vector2((col+.5f)/256,(row+.5f)/128)-center;float a=(d.x*y.y-d.y*y.x)/det,b=(x.x*d.y-x.y*d.x)/det;
                    if(a*a+b*b<.8f){if(masked[i].r+masked[i].g+masked[i].b>.04f)inside++;float e=Mathf.Max(Mathf.Abs(native[i].r-masked[i].r),Mathf.Abs(native[i].g-masked[i].g),Mathf.Abs(native[i].b-masked[i].b));if(e>error){error=e;maxIndex=i;}}
                    if(a*a+b*b>1.2f){if(native[i].r+native[i].g+native[i].b>.04f)outsideNative++;outsideClean &= masked[i].r+masked[i].g+masked[i].b<.02f;}
                }
                Check(outsideClean,"TMP escaped ellipse");
                Check(inside>0 && outsideNative>0 && error<.08f,$"SDF/alpha/outline appearance changed: inside={inside}, outside={outsideNative}, error={error}, pixel={maxIndex%256},{maxIndex/256}, native={native[maxIndex]}, masked={masked[maxIndex]}");
                var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.layer=29;wall.transform.position=camera.transform.position+Vector3.forward*2;wall.transform.localScale=new Vector3(10,10,.1f);var wallMaterial=new Material(Shader.Find("Universal Render Pipeline/Unlit"));wallMaterial.SetColor("_BaseColor",Color.black);wall.GetComponent<Renderer>().sharedMaterial=wallMaterial;
                try{Check(render().All(c=>c.r+c.g+c.b<.02f),"TMP revealed through opaque wall");}finally{Object.DestroyImmediate(wall);Object.DestroyImmediate(wallMaterial);}
                int revealed=0,hidden=0;Get<UnityEngine.Events.UnityEvent>(content,"onRevealed").AddListener(()=>revealed++);Get<UnityEngine.Events.UnityEvent>(content,"onHidden").AddListener(()=>hidden++);
                Set(content,"revealMode",Hand3DOKRevealable.RevealMode.RevealPermanent);content.RestorePermanentState(false);Call(observer,"UpdateObservation",.5f);Check(content.IsPermanentlyResolved && revealed==1,"TMP RevealPermanent observation/event failed");Set(view,"active",false);Check(render().Count(c=>c.r+c.g+c.b>.04f)>inside,"Permanent TMP remained masked");
                Set(content,"revealMode",Hand3DOKRevealable.RevealMode.HidePermanent);content.RestorePermanentState(false);Set(view,"active",true);Call(observer,"UpdateObservation",.5f);Check(content.IsPermanentlyResolved && hidden==1 && render().All(c=>c.r+c.g+c.b<.02f),"TMP HidePermanent failed");
                Check(text.font==font && text.fontSharedMaterial==preset && text.fontSize==10 && text.color==vertexColor && EditorJsonUtility.ToJson(preset)==materialBefore,"TMP font/preset/color properties were mutated");
                content.RestorePermanentState(false);Set(content,"revealMode",Hand3DOKRevealable.RevealMode.WhileViewing);content.RestorePermanentState(false);text.text="LOCALIZED TEXT";text.ForceMeshUpdate(true,true);Check(renderer.forceRenderingOff,"TMP text regeneration leaked normal renderer");Check(render().Any(c=>c.r+c.g+c.b>.04f),"Updated text failed to render through mask");
                if(scenario=="tmp_standard")
                {
                    var fallback=TMPro.TMP_SubMesh.AddSubTextObject(text,new TMPro.MaterialReference(1,font,null,preset,0));
                    TMPro.TMPro_EventManager.TEXT_CHANGED_EVENT.Call(text);
                    Check(content.RendererCount==2 && fallback.GetComponent<Renderer>().forceRenderingOff,"New TMP fallback submesh leaked normal rendering");
                    Set(content,"revealMode",Hand3DOKRevealable.RevealMode.HidePermanent);content.RestorePermanentState(true);TMPro.TMPro_EventManager.TEXT_CHANGED_EVENT.Call(text);
                    Check(fallback.GetComponent<Renderer>().forceRenderingOff,"Resolved hidden TMP fallback became visible");
                    var cache=Get<object>(content,"revealMaterials");var copies=(System.Collections.IDictionary)cache.GetType().GetField("copies",Flags).GetValue(cache);
                    Check(copies.Count==1,"TMP reused preset allocated duplicate materials");Call(content,"OnDisable");Check(copies.Count==0,"TMP temporary material cache was not released");
                }
            }
            finally
            {
                if(content!=null)Call(content,"OnDisable");rendererData.rendererFeatures.Remove(feature);foreach(var existing in existingFeatures)existing.SetActive(true);rendererData.SetDirty();feature.Dispose();Object.DestroyImmediate(feature);Object.DestroyImmediate(text.gameObject);Object.DestroyImmediate(preset);Object.DestroyImmediate(pixels);camera.targetTexture=null;texture.Release();Object.DestroyImmediate(texture);
            }
        }
        static void OKRestore(bool universal,bool mouse,string scenario)
        {
            var f=Create(universal);Mask(f,3);
            var input=f.input;var starter=Get<StarterAssets.StarterAssetsInputs>(input,"starterInputs");
            var player=Get<UnityEngine.InputSystem.PlayerInput>(input,"playerInput");
            var device=mouse?(UnityEngine.InputSystem.InputDevice)UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Mouse>():UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Gamepad>();
            var arm=new UnityEngine.InputSystem.InputAction("Physical arm",UnityEngine.InputSystem.InputActionType.Button,
                mouse?"<Mouse>/rightButton":"<Gamepad>/rightTrigger");
            var gameplay=Get<UnityEngine.InputSystem.InputAction[]>(input,"blockedGameplay");
            var view=f.rig.gameObject.AddComponent<Hand3DOKView>();Call(view,"Awake");
            Set(input,"okView",view);Set(f.arm,"okView",view);Set(f.rig,"okView",view);
            var camera=new GameObject("Restore world camera").AddComponent<Camera>();Set(view,"worldCamera",camera);
            var definition=ScriptableObject.CreateInstance<Hand3DOKViewAction>();
            Set(f.actions,"bindings",new[]{new Hand3DPoseActions.Binding{gesture=(FlexedFingers)3,actions=new Hand3DGestureAction[]{definition}}});
            Action<bool> physical=held=>
            {
                // Editor-mode fixture: change the device control state directly, without
                // depending on the player loop's event routing while outside Play.
                if(mouse)UnityEngine.InputSystem.LowLevel.InputState.Change(device,
                    new UnityEngine.InputSystem.LowLevel.MouseState().WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Right,held));
                else UnityEngine.InputSystem.LowLevel.InputState.Change(((UnityEngine.InputSystem.Gamepad)device).rightTrigger,held?1f:0f);
                Check(arm.IsPressed()==held,"Physical arm fixture did not update its action");
            };
            try
            {
                for(int i=0;i<gameplay.Length;i++){gameplay[i]=new UnityEngine.InputSystem.InputAction("Restore gameplay "+i,UnityEngine.InputSystem.InputActionType.Value);gameplay[i].Enable();}
                Set(input,"armMode",arm);Set(input,"initialized",true);Set(player,"m_InputActive",true);arm.Enable();physical(true);
                starter.cursorInputForLook=true;Call(input,"SetGameplayBlocked",true);
                Check(f.actions.TryExecute(mouse?Hand3DActionInput.Mouse:Hand3DActionInput.Gamepad),"Restore fixture entry rejected");
                Call(view,"Tick",1f,true);Call(f.arm,"UpdateMovement",.016f);Call(f.rig,"UpdateRig",.016f);
                Check(view.Weight==1f && starter.cursorInputForLook && !input.IsArmModeActive,"Viewer did not free camera");
                if(scenario=="released" || scenario=="late_press")physical(false);
                if(scenario=="pause")
                {
                    float weight=view.Weight;Call(view,"Tick",1f,false);Check(view.Weight==weight,"Pause advanced presentation");
                    Set(input,"waitForRelease",true);Call(view,"Tick",.01f,true);
                }
                Call(input,"ProcessOKViewInput",false,false);Call(input,"ProcessOKViewInput",true,true);
                Check(view.IsExiting,"Second action did not exit");
                Call(view,"Tick",.05f,true);Check(!input.IsArmModeActive,"Control restored before transition ended");
                if(scenario=="late_press")physical(true);
                if(scenario=="handedit"){f.arm.ToggleMode();Call(f.arm,"UpdateMovement",1f);}
                starter.LookInput(new Vector2(4,7));
                Call(view,"Tick",1f,true);
                bool expected=scenario!="released" && scenario!="handedit";
                Check(!view.IsPresenting && input.IsArmModeActive==expected && !Get<bool>(input,"waitForRelease"),
                    $"Exit ignored current physical arm state: expected={expected}, arm={input.IsArmModeActive}, physical={input.IsArmButtonHeld}, inputEnabled={input.isActiveAndEnabled}, playerEnabled={player.isActiveAndEnabled}, playerActive={player.inputIsActive}, initialized={Get<bool>(input,"initialized")}, focus={Get<bool>(input,"hasFocus")}, paused={Get<bool>(input,"applicationPaused")}, scale={Time.timeScale}, editing={f.arm.Modes.IsEditing}, transition={f.arm.Modes.IsTransitioning}");
                Check(Get<bool>(input,"gameplayBlocked")==expected && starter.cursorInputForLook==!expected,"Look ownership incorrect on exit");
                Check(gameplay.All(a=>a.enabled==!expected),"Gameplay action block not restored synchronously");
                if(expected)
                {
                    Check(starter.look==Vector2.zero && Get<bool>(f.arm,"controlling"),"Camera delta leaked or arm movement was not restored");
                    Vector2 before=Get<Vector2>(f.arm,"targetScreenPosition");f.arm.MoveHand(new Vector2(10,6),true);
                    Check(Get<Vector2>(f.arm,"targetScreenPosition")!=before,"Arm did not accept movement after exit");
                }
                if(scenario=="release_after")
                {physical(false);Check(!input.IsArmButtonHeld,"Release not observed");Call(input,"EndArmMode");Call(input,"SetGameplayBlocked",false);Check(!input.IsArmModeActive && starter.cursorInputForLook,"Release failed to restore Look");}
                if(scenario=="rapid")
                {
                    Check(Get<bool>(input,"okViewWaitForActionRelease"),"Action release protection was lost");
                    Call(input,"ProcessOKViewInput",true,true);Check(!view.IsPresenting,"Held action reentered viewer");
                }
            }
            finally
            {
                view.StopImmediately();Call(input,"EndArmMode");Call(input,"SetGameplayBlocked",false);Set(input,"initialized",false);
                foreach(var a in gameplay)a.Dispose();arm.Dispose();UnityEngine.InputSystem.InputSystem.RemoveDevice(device);Object.DestroyImmediate(definition);
            }
        }
        static void OKCalibration(Fixture f,Hand3DOKView view,Camera world,string scenario)
        {
            Transform anchor=Hand3DOKViewCalibration.CreateAnchor(view);
            Check(anchor.parent==f.arm.Hand && view.OpeningAnchor==anchor,"Anchor is not attached to wrist");
            anchor.localPosition+=new Vector3(.023f,-.012f,.004f);
            Vector3 edited=anchor.localPosition;
            var image=Get<UnityEngine.UI.RawImage>(f.original,"armImage");Set(view,"armDisplay",image);
            if(scenario=="calibration_clipped")
            {
                image.rectTransform.anchorMin=image.rectTransform.anchorMax=Vector2.zero;
                image.rectTransform.pivot=Vector2.zero;image.rectTransform.anchoredPosition=Vector2.zero;image.rectTransform.sizeDelta=new Vector2(10,10);
                Canvas.ForceUpdateCanvases();
                Vector3 before=Get<Vector3>(view,"openingPosition"),root=view.transform.position;
                Check(!view.TryAlignOpeningToScreenCenter(out _),"Calibration accepted an invisible screen centre");
                Check(before==Get<Vector3>(view,"openingPosition") && root==view.transform.position,"Failed calibration changed presentation");return;
            }
            foreach(float aspect in scenario=="calibration_layout"?new[]{4f/3,16f/9,21f/9}:new[]{16f/9})
            {
                if(scenario=="calibration_layout")
                {
                    f.arm.ArmCamera.aspect=aspect;
                    image.uvRect=new Rect(.1f,.05f,.8f,.9f);
                    image.rectTransform.localScale=new Vector3(1.1f,.95f,1);
                    image.rectTransform.anchoredPosition+=new Vector2(7,-3);
                    Canvas.ForceUpdateCanvases();
                }
                Quaternion rotation=view.transform.rotation,wrist=f.arm.Hand.rotation;
                Vector3 scale=view.transform.localScale;float fov=world.fieldOfView;
                Check(view.TryAlignOpeningToScreenCenter(out string reason),"Alignment failed: "+reason);
                Check(view.TryGetCalibrationProjection(out Vector2 opening,out Vector2 center,out reason) && Vector2.Distance(opening,center)<.1f,"Rendered opening not centred: "+reason);
                Check(Quaternion.Angle(rotation,view.transform.rotation)<.01f && Quaternion.Angle(wrist,f.arm.Hand.rotation)<.01f && scale==view.transform.localScale && fov==world.fieldOfView,"Alignment modified orientation, scale or FOV");
                for(int i=0;i<12;i++)
                {
                    f.arm.ArmCamera.transform.Rotate(1f,3f,0f,Space.World);
                    Call(f.arm,"UpdateMovement",.016f);Call(f.rig,"UpdateRig",.016f);
                    Check(anchor.localPosition==edited,"Locked presentation overwrote anchor editing");
                    Check(view.TryGetCalibrationProjection(out opening,out center,out reason) && Vector2.Distance(opening,center)<.1f,"Calibration drifted on camera rotation");
                }
            }
            if(scenario=="calibration_persistence")
            {
                string path=view.gameObject.scene.path;byte[] original=File.ReadAllBytes(path);
                string clipboard=EditorGUIUtility.systemCopyBuffer,key="Metroidbrainia.OKView.Calibration.v1",session=SessionState.GetString(key,"");
                try
                {
                    // Only the marked isolated validation project is opened by this runner.
                    EditorSceneManager.SaveScene(view.gameObject.scene);
                    Vector3 calibrated=Get<Vector3>(view,"openingPosition");
                    Hand3DOKViewCalibration.Copy(view);
                    Set(view,"openingPosition",Vector3.one);anchor.localPosition=Vector3.one;
                    Hand3DOKViewCalibration.Apply(view);Undo.FlushUndoRecordObjects();
                    Check(Get<Vector3>(view,"openingPosition")==calibrated && anchor.localPosition==edited,"Copy/apply lost calibration");
                    Undo.PerformUndo();Check(Get<Vector3>(view,"openingPosition")==Vector3.one && anchor.localPosition==Vector3.one,"Calibration Undo failed");
                    Undo.PerformRedo();Check(Get<Vector3>(view,"openingPosition")==calibrated && anchor.localPosition==edited,"Calibration Redo failed");
                    var other=new GameObject("Other calibration owner").AddComponent<Hand3DOKView>();
                    bool rejected=false;try{Hand3DOKViewCalibration.Apply(other);}catch(InvalidOperationException){rejected=true;}
                    Check(rejected,"Calibration applied to a different owner");Object.DestroyImmediate(other);
                }
                finally { File.WriteAllBytes(path,original);EditorGUIUtility.systemCopyBuffer=clipboard;SessionState.SetString(key,session); }
            }
        }
        static void DocumentDiagnostics(string scenario)
        {
            var f=Create(true);Mask(f,3);Move(f,f.center);
            var interactor=(Hand3DDocumentInteractor)f.document;var detection=Get<Hand3DContactDetection>(interactor,"detection");
            var doc=NewDocument(f,f.center,scenario=="reach"?1.2f:.7f);int picked=0;
            Get<UnityEngine.Events.UnityEvent>(doc,"onPickedUp").AddListener(()=>picked++);
            if(scenario=="callback_destroyed")Get<UnityEngine.Events.UnityEvent>(doc,"onPickedUp").AddListener(()=>Object.DestroyImmediate(doc.gameObject));
            if(scenario=="off" || scenario=="throttle" || scenario=="display_transition")Move(f,f.center+Vector2.right*200);
            if(scenario=="references")detection.Configure(null,detection.HandPoint,Get<UnityEngine.UI.RawImage>(f.original,"armImage"),null,Vector2.zero,Physics.DefaultRaycastLayers);
            if(scenario=="not_ready")Get<MeshRenderer>(doc,"worldRenderer").enabled=false;
            if(scenario=="obstacle")
            {var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.transform.position=f.camera.ScreenToWorldPoint(new Vector3(f.center.x,f.center.y,.35f));wall.transform.localScale=Vector3.one*.1f;}
            if(scenario=="handedit"){f.arm.ToggleMode();Call(f.arm,"UpdateMovement",1f);Call(f.rig,"UpdateRig",1f);}
            if(scenario=="projection")Get<Transform>(f.original,"marker").position=f.arm.ArmCamera.transform.position-f.arm.ArmCamera.transform.forward*.1f;
            if(scenario=="display")Set(f.rig.GetComponent<Hand3DDocumentDisplay>(),"paperGrip",null);
            var logs=new List<string>();Application.LogCallback capture=(message,stack,type)=>{if(message.StartsWith("[Hand3D Documents]"))logs.Add(message);};
            Application.logMessageReceived+=capture;
            try
            {
                Set(interactor,"debugContact",scenario!="off");Call(interactor,"Tick",1f/60);
                if(scenario=="off"){Check(logs.Count==0,"Debug-off emitted diagnostic logs");return;}
                string expected=scenario=="references"?"References":scenario=="not_ready"?"BindingNotReady":scenario=="reach"?"Reach":scenario=="obstacle"?"Obstacle"
                    :scenario=="pickup"?"Acquired":scenario=="handedit"?"ControlMode":scenario=="projection"?"HandProjection":scenario=="display" || scenario=="callback_destroyed"?"PickupRejected":"VisualContact";
                Check(logs.Count==1 && logs[0].Contains("stage="+expected),"Wrong/missing diagnostic: "+string.Join(" | ",logs));
                Check(logs[0].Contains("gesture=") && logs[0].Contains("detection=") && logs[0].Contains("coordinator="),"Missing diagnostic context");
                if(scenario=="references")Check(logs[0].Contains("missing world camera"),"Reference rejection was not explained");
                if(scenario=="not_ready")Check(logs[0].Contains("renderer disabled"),"Binding rejection was not explained");
                if(scenario=="obstacle")Check(logs[0].Contains("blockerDistance=") && logs[0].Contains("occlusionRay="),"Missing obstacle distances");
                if(scenario=="pickup")Check(picked==1 && interactor.IsHolding && logs[0].Contains("onPickedUp dispatched"),"Pickup/event diagnostic changed behavior");
                if(scenario=="display")Check(!interactor.IsHolding && picked==0 && logs[0].Contains("missing visual root/grip"),"Display rejection not diagnosed");
                if(scenario=="callback_destroyed")Check(picked==1 && logs[0].Contains("onPickedUp dispatched"),"Callback destruction broke diagnostic/event ordering");
                if(scenario=="display_transition")
                {
                    Set(f.rig.GetComponent<Hand3DDocumentDisplay>(),"paperGrip",null);Move(f,f.center);Call(interactor,"Tick",1f/60);
                    Check(logs.Count==2 && logs[1].Contains("stage=PickupRejected"),"Transient pickup rejection was hidden by log throttling");
                    for(int i=0;i<60;i++)Call(interactor,"Tick",1f/60);
                    Check(logs.Count==2 && picked==0,"Repeated display rejection flooded logs or invoked pickup");
                }
                if(scenario=="throttle")
                {
                    Check(logs[0].Contains("separation=") && logs[0].Contains("tolerance=") && logs[0].Contains("collider="),"Missing visual metrics");
                    for(int i=0;i<120;i++)Call(interactor,"Tick",1f/60);
                    Check(logs.Count==1,"Repeated frames flooded the console");
                    double now=Time.unscaledTimeAsDouble;
                    for(int i=1;i<=6;i++)Call(interactor,"ReportDiagnostic",now+i*2.1);
                    Check(logs.Count==4 && logs.Count(l=>l.Contains("Summary"))==3,"Waiting summaries were not capped at three");
                    Set(interactor,"debugContact",false);Call(interactor,"Tick",1f/60);Check(logs.Count==4,"Turning diagnostics off did not stop logs");
                }
            }
            finally {Application.logMessageReceived-=capture;}
        }
        static void DocumentResponse(string scenario)
        {
            var f=Create(true);Mask(f,3);
            var interactor=(Hand3DDocumentInteractor)f.document;var display=f.rig.GetComponent<Hand3DDocumentDisplay>();
            var doc=NewDocument(f,f.center,scenario=="far"?1.2f:.7f);int picked=0;Get<UnityEngine.Events.UnityEvent>(doc,"onPickedUp").AddListener(()=>picked++);
            if(scenario=="manual")
            {
                var binding=doc.gameObject.AddComponent<Hand3DDocumentBinding>();Set(binding,"document",doc);
                foreach(string field in new[]{"worldRenderer","worldCollider","heldSprite","localizedText","onPickedUp"})Set(binding,field,doc.GetType().GetField(field,Flags).GetValue(doc));
                Call(binding,"OnEnable");
            }
            if(scenario=="wall")
            {var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.transform.position=f.camera.ScreenToWorldPoint(new Vector3(f.center.x,f.center.y,.35f));wall.transform.localScale=Vector3.one*.1f;}
            if(scenario=="dense")
                for(int i=0;i<40;i++){var blocker=GameObject.CreatePrimitive(PrimitiveType.Cube);blocker.transform.position=f.camera.ScreenToWorldPoint(new Vector3(f.center.x+250,f.center.y,.5f));blocker.transform.localScale=Vector3.one*.002f;}
            bool fast=scenario=="spawned_fast" || scenario=="registered_fast";
            bool delayed=scenario=="activated_slow" || scenario=="spawned_fast";
            if(delayed)doc.gameObject.SetActive(false);
            if(scenario=="source_reach")Set(doc,"maxInteractionDistance",.1f);
            if(delayed || scenario=="registered_fast" || scenario=="source_reach")
            {
                Move(f,f.center-Vector2.right*120);Call(interactor,"Tick",1f/60);
                Check(!interactor.IsHolding,"Setup acquired outside contact");
                if(scenario=="spawned_fast")
                {
                    Object.DestroyImmediate(doc.gameObject);doc=NewDocument(f,f.center,.7f);
                    Get<UnityEngine.Events.UnityEvent>(doc,"onPickedUp").AddListener(()=>picked++);
                }
                else if(delayed)doc.gameObject.SetActive(true);
                if(scenario=="source_reach")Set(doc,"maxInteractionDistance",1.5f);
            }
            Move(f,f.center+Vector2.right*(fast?120:scenario=="activated_slow"?-Get<float>(f.original,"documentRadius")*.8f:scenario=="no_contact"?200:0));
            Call(interactor,"Tick",1f/60);
            bool expected=scenario!="no_contact" && scenario!="far" && scenario!="wall";
            Check(interactor.IsHolding==expected,"First-frame result: "+scenario+"; elapsed="+Get<float>(interactor,"discoveryElapsed")+"; "+Get<string>(interactor,"reason"));
            Check(picked==(expected?1:0),"Pickup event count on first contact: "+scenario);
            if(scenario=="dense")Check(Get<Collider[]>(interactor,"nearbyColliders").Length>32,"Dense local query was not tested beyond its initial buffer");
            if(!expected)return;
            Call(interactor,"Tick",1f/60);Check(picked==1,"Held contact repeated pickup event");
            Set(f.input,"<IsArmModeActive>k__BackingField",false);Call(interactor,"Tick",1f/60);Call(display,"Tick",1f);
            Check(!interactor.IsHolding && Get<MeshRenderer>(doc,"worldRenderer").enabled && Get<Collider>(doc,"worldCollider").enabled,"First-frame pickup did not return correctly");
        }
        static DocumentHandInteractable NewDocument(Fixture f,Vector2 screen,float depth)
        {
            var template=Object.FindObjectsByType<DocumentHandInteractable>(FindObjectsInactive.Include,FindObjectsSortMode.None).First(d=>Get<Sprite>(d,"heldSprite")!=null);
            var paper=GameObject.CreatePrimitive(PrimitiveType.Quad);paper.name="Automatic document";paper.transform.localScale=Vector3.one*.02f;
            paper.transform.position=f.camera.ScreenToWorldPoint(new Vector3(screen.x,screen.y,depth));
            var document=paper.AddComponent<DocumentHandInteractable>();
            Set(document,"worldRenderer",paper.GetComponent<MeshRenderer>());Set(document,"worldCollider",paper.GetComponent<Collider>());
            Set(document,"heldSprite",Get<Sprite>(template,"heldSprite"));Set(document,"localizedText",Get<UnityEngine.Localization.LocalizedString>(template,"localizedText"));
            Set(document,"documentFont",template.DocumentFont);Set(document,"documentFontSize",37f);Set(document,"documentTextColor",Color.blue);
            Set(document,"maxInteractionDistance",1.5f);Set(document,"onPickedUp",new UnityEngine.Events.UnityEvent());return document;
        }
        static void AutomaticDocument(string scenario)
        {
            var f=Create(true);Mask(f,3);Move(f,f.center);
            var interactor=(Hand3DDocumentInteractor)f.document;
            var display=f.rig.GetComponent<Hand3DDocumentDisplay>();
            var doc=NewDocument(f,f.center,scenario=="reach"?1.2f:.7f);
            var renderer=Get<MeshRenderer>(doc,"worldRenderer");var collider=Get<Collider>(doc,"worldCollider");
            var originalEvent=Get<UnityEngine.Events.UnityEvent>(doc,"onPickedUp");int picked=0;originalEvent.AddListener(()=>picked++);
            string serialized=EditorJsonUtility.ToJson(doc);Vector3 position=doc.transform.position,scale=doc.transform.localScale;Quaternion rotation=doc.transform.rotation;
            Hand3DDocumentBinding manual=null;int manualPicked=0;Scene other=default;
            if(scenario=="manual")
            {
                manual=doc.gameObject.AddComponent<Hand3DDocumentBinding>();Set(manual,"document",doc);Set(manual,"worldRenderer",renderer);Set(manual,"worldCollider",collider);
                Set(manual,"heldSprite",Get<Sprite>(doc,"heldSprite"));Set(manual,"localizedText",Get<UnityEngine.Localization.LocalizedString>(doc,"localizedText"));
                Set(manual,"maxInteractionDistance",.2f);var ev=new UnityEngine.Events.UnityEvent();ev.AddListener(()=>manualPicked++);Set(manual,"onPickedUp",ev);Call(manual,"OnEnable");
            }
            if(scenario=="activation")doc.gameObject.SetActive(false);
            if(scenario=="spawn")Object.DestroyImmediate(doc.gameObject);
            if(scenario=="initial_state"){renderer.enabled=false;collider.enabled=false;}
            if(scenario=="other_scene")
            {other=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);SceneManager.MoveGameObjectToScene(doc.gameObject,other);}
            if(scenario=="several")
            {var second=NewDocument(f,f.center+Vector2.right*200,.7f);Set(second,"documentFontSize",61f);Set(second,"documentTextColor",Color.red);}
            if(scenario=="wall")
            {var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.transform.position=f.camera.ScreenToWorldPoint(new Vector3(f.center.x,f.center.y,.35f));wall.transform.localScale=Vector3.one*.1f;}
            if(scenario=="occupied")Check(f.coordinator.TryAcquire(f.door,Hand3DInteractionState.Door,true,Quaternion.identity),"Could not acquire door for document exclusion");
            try
            {
                Call(interactor,"Tick",.02f);
                if(scenario=="spawn")
                {doc=NewDocument(f,f.center,.7f);originalEvent=Get<UnityEngine.Events.UnityEvent>(doc,"onPickedUp");originalEvent.AddListener(()=>picked++);renderer=Get<MeshRenderer>(doc,"worldRenderer");collider=Get<Collider>(doc,"worldCollider");Call(interactor,"Tick",1.1f);}
                if(scenario=="activation")
                {Check(doc.GetComponent<Hand3DDocumentBinding>()==null,"Inactive document was modified");doc.gameObject.SetActive(true);Call(interactor,"Tick",1.1f);}
                if(scenario=="other_scene")
                {Check(doc.GetComponent<Hand3DDocumentBinding>()==null && !interactor.IsHolding && picked==0,"Cross-scene discovery/pickup");return;}
                var binding=doc.GetComponent<Hand3DDocumentBinding>();Check(binding!=null && binding.Document==doc,"Missing automatically configured binding");
                if(scenario=="manual")
                {
                    Check(binding==manual && binding.MaximumDistance==.2f && !interactor.IsHolding && picked==0,"Manual settings overwritten");
                    Set(binding,"maxInteractionDistance",1.5f);Call(interactor,"Tick",.02f);
                    Check(interactor.IsHolding && manualPicked==1 && picked==0,"Manual event override was replaced");return;
                }
                if(scenario=="reach" || scenario=="wall" || scenario=="initial_state" || scenario=="occupied")
                {
                    Check(!interactor.IsHolding && picked==0,"Invalid document was picked up: "+scenario);
                    if(scenario=="initial_state")Check(!renderer.enabled && !collider.enabled,"Discovery changed initial renderer/collider state");
                    return;
                }
                Check(interactor.ActiveDocument==binding && picked==1 && f.coordinator.Owner==interactor,"Automatic document not held exclusively/exactly once: "+Get<string>(interactor,"reason")+"; ready="+binding.IsReady+"; picked="+picked);
                Check(!renderer.enabled && !collider.enabled,"Held world document not hidden");
                Check(ReferenceEquals(Get<UnityEngine.Localization.LocalizedString>(binding,"localizedText"),Get<UnityEngine.Localization.LocalizedString>(doc,"localizedText")),"LocalizedString was replaced");
                Check(ReferenceEquals(Get<UnityEngine.Events.UnityEvent>(binding,"onPickedUp"),originalEvent),"Pickup listeners were copied instead of reusing the source event");
                var image=Get<UnityEngine.UI.Image>(display,"documentImage");var text=Get<TMPro.TMP_Text>(display,"documentText");
                Check(image.sprite==Get<Sprite>(doc,"heldSprite") && text.font==doc.DocumentFont && text.fontSize==doc.DocumentFontSize && text.color==doc.DocumentTextColor,"Document presentation/style changed");
                Check(ReferenceEquals(Get<UnityEngine.Localization.LocalizedString>(display,"activeText"),Get<UnityEngine.Localization.LocalizedString>(doc,"localizedText")),"Display not subscribed to source localization");
                Call(display,"UpdateText","Focused localized update");Check(text.text=="Focused localized update","Localization callback did not update text");
                var overlay=Get<Hand3DThumbOverlay>(display,"thumbOverlay");Check(overlay.IsConfigured && overlay.HasValidMask && overlay.gameObject.activeSelf,"Thumb overlay routing/configuration lost");
                Mask(f,29);Check(!f.actions.TryExecute(),"Point action accepted while holding a document");Mask(f,3);
                Call(interactor,"Tick",1.1f);Check(picked==1 && doc.GetComponents<Hand3DDocumentBinding>().Length==1,"Refresh duplicated binding/event");
                Check(doc.transform.position==position && doc.transform.localScale==scale && Quaternion.Angle(doc.transform.rotation,rotation)<.001f,"World placement changed");
                Set(f.input,"<IsArmModeActive>k__BackingField",false);Call(interactor,"Tick",.02f);Call(display,"Tick",1f);Call(f.rig,"UpdateRig",1f);
                Check(!interactor.IsHolding && renderer.enabled && collider.enabled && !overlay.gameObject.activeSelf,"Release did not restore document/overlay");
                if(scenario=="source_refresh")
                {
                    Set(doc,"maxInteractionDistance",.1f);Set(f.input,"<IsArmModeActive>k__BackingField",true);Call(interactor,"Tick",.02f);
                    Check(binding.MaximumDistance==.1f && !interactor.IsHolding && picked==1,"Changed source reach was ignored before the next discovery");
                    Set(f.input,"<IsArmModeActive>k__BackingField",false);
                    Set(doc,"maxInteractionDistance",1.5f);Call(interactor,"Tick",1.1f);
                }
                if(scenario=="activation")
                {doc.gameObject.SetActive(false);doc.gameObject.SetActive(true);Call(interactor,"Tick",1.1f);Check(doc.GetComponents<Hand3DDocumentBinding>().Length==1,"Reactivation duplicated binding");}
                if(scenario!="spawn")Check(EditorJsonUtility.ToJson(doc)==serialized,"Original serialized document data changed");
                Set(f.input,"<IsArmModeActive>k__BackingField",true);Move(f,f.center);Call(interactor,"Tick",.02f);
                Check(interactor.IsHolding && picked==2,"Second pickup did not emit exactly one original event");
            }
            finally
            {
                if(f.coordinator.IsOccupied)f.coordinator.CancelSession();Call(display,"Tick",1f);
                if(other.IsValid())EditorSceneManager.CloseScene(other,true);
            }
        }
        static void Automatic(bool universal,string scenario)
        {
            var f=Create(universal);var bell=MakeBell(f,f.center,scenario=="original_reach"?1.9f:.7f);
            bool expected=true;BellInteractable front=null;Scene other=default;
            if(scenario=="empty" || scenario=="destroyed"){Object.DestroyImmediate(bell.gameObject);expected=false;}
            if(scenario=="beside" || scenario=="positive_tolerance")
            {
                bell.transform.position=f.camera.ScreenToWorldPoint(new Vector3(f.center.x+25,f.center.y,.7f));bell.transform.localScale=Vector3.one*.008f;
                if(scenario=="positive_tolerance")Bind(f,100,bell);expected=false;
            }
            if(scenario=="original_reach")expected=false;
            if(scenario=="override_reach")
            {Bind(f,0,bell);Get<Hand3DPointInteractor.Target[]>(f.point,"targets")[0].maximumDistance=.3f;expected=false;}
            BellSequencePuzzle puzzle=null;
            if(scenario=="duplicate_targets")
            {
                Bind(f,0,bell,bell);puzzle=new GameObject("Duplicate target counter").AddComponent<BellSequencePuzzle>();
                Set(puzzle,"requiredSequence",new List<BellInteractable>{bell,bell,bell,bell});Set(bell,"puzzle",puzzle);
            }
            if(scenario=="aligned" || scenario=="disabled_front")
            {
                front=MakeBell(f,f.center,.35f);Bind(f,0,bell);
                if(scenario=="disabled_front"){front.enabled=false;expected=false;}
            }
            if(scenario=="closed_door")
            {
                var door=(DoorHandInteractable)typeof(Phase1Validation).GetMethod("Door",Flags).Invoke(null,new object[]{f.original,"Closed Point blocker",f.center,.35f,false,true});
                var panel=GameObject.CreatePrimitive(PrimitiveType.Cube);panel.transform.position=f.camera.ScreenToWorldPoint(new Vector3(f.center.x,f.center.y,.35f));
                panel.transform.localScale=Vector3.one*.1f;panel.transform.SetParent(door.transform,true);expected=false;
            }
            if(scenario=="parent_receiver")
            {
                bell.GetComponent<Collider>().enabled=false;
                var child=new GameObject("Point child collider");child.transform.SetParent(bell.transform,false);child.AddComponent<SphereCollider>().radius=.5f;
            }
            if(scenario=="trigger_receiver")bell.GetComponent<Collider>().isTrigger=true;
            if(scenario=="player_collider")
            {
                var own=GameObject.CreatePrimitive(PrimitiveType.Cube);own.transform.position=f.camera.ScreenToWorldPoint(new Vector3(f.center.x,f.center.y,.3f));
                own.transform.localScale=Vector3.one*.1f;own.transform.SetParent(f.input.PlayerRoot,true);
            }
            if(scenario=="other_scene")
            {other=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);SceneManager.MoveGameObjectToScene(bell.gameObject,other);expected=false;}
            Hand3DEventAction ev=null;
            if(scenario=="destroyed_before" || scenario=="collider_disabled_before" || scenario=="receiver_disabled_before" || scenario=="late_blocker")
            {
                expected=false;ev=ScriptableObject.CreateInstance<Hand3DEventAction>();var data=new SerializedObject(ev);
                data.FindProperty("priority").intValue=-10;data.ApplyModifiedPropertiesWithoutUndo();
                var binding=Get<Hand3DPoseActions.Binding[]>(f.actions,"bindings")[0];binding.actions=new[]{(Hand3DGestureAction)ev}.Concat(binding.actions).ToArray();
                if(scenario=="destroyed_before")binding.onEvent.AddListener(()=>Object.DestroyImmediate(bell.gameObject));
                else if(scenario=="collider_disabled_before")binding.onEvent.AddListener(()=>bell.GetComponent<Collider>().enabled=false);
                else if(scenario=="receiver_disabled_before")binding.onEvent.AddListener(()=>bell.enabled=false);
                else binding.onEvent.AddListener(()=>
                {
                    var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.transform.position=f.camera.ScreenToWorldPoint(new Vector3(f.center.x,f.center.y,.35f));wall.transform.localScale=Vector3.one*.1f;
                });
            }
            try
            {
                Check(f.actions.TryExecute(),"Automatic contact blocked visual PointClick: "+scenario);
                Check(f.point.LastAccepted==expected && f.actions.LastActionError==null,"Automatic Point acceptance changed: "+scenario);
                if(expected)Check(f.point.LastTarget==(front!=null?front:bell),"Automatic selection skipped the first receiver");
                if(bell!=null)Check(Get<bool>(bell,"swinging")== (expected && front==null),"Rear/rejected bell activated: "+scenario);
                if(puzzle!=null)Check(puzzle.NextExpectedIndex==1,"Duplicate manual targets/actions emitted multiple activations");
                Call(f.actions,"Tick",.04f);Check(f.actions.PointClickWeight>0,"PointClick missing: "+scenario);
            }
            finally
            {
                if(ev!=null)Object.DestroyImmediate(ev);
                if(other.IsValid())EditorSceneManager.CloseScene(other,true);
            }
        }
        static void Masks(bool universal)
        {
            var f=Create(universal);var bell=MakeBell(f,f.center);Bind(f,0,bell);
            for(int mask=0;mask<32;mask++)
            {Finish(f);Mask(f,mask);Move(f,f.center);Set(bell,"swinging",false);bool executed=f.actions.TryExecute();Check(executed==(mask==29),"Unexpected action for mask "+mask);Check(Get<bool>(bell,"swinging")== (mask==29),"Unexpected world activation mask "+mask);Check((int)f.state.Current==mask,"Action modified logical fingers");}
        }
        static void Reentrant(bool universal)
        {
            var f=Create(universal);var item=ObjectAt<LightSwitchInteractable>(f,f.center,.7f);Set(item,"switchTransform",item.transform);Call(item,"Awake");Bind(f,0,item);
            int on=0,off=0;item.OnTurnedOn.AddListener(()=>
            {on++;f.point.enabled=false;Call(f.point,"OnDisable");f.point.enabled=true;Call(item,"OnDisable");});item.OnTurnedOff.AddListener(()=>off++);
            Check(f.actions.TryExecute() && item.IsOn && on==1 && off==0,"Disable/re-enable callback allowed a duplicate world definition to toggle twice");
        }
        static void Geometry(bool universal)
        {
            var rig=Load();var finger=rig.Fingers.Single(f=>f.Finger==Finger.Index);var distal=finger.Joints.Last().Bone;
            var skin=rig.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(s=>Array.IndexOf(s.bones,distal)>=0);
            int index=Array.IndexOf(skin.bones,distal);var weights=skin.sharedMesh.boneWeights;var mesh=new Mesh();int[] cap;
            try
            {
                skin.BakeMesh(mesh,true);var vertices=mesh.vertices;var axis=(distal.position-finger.Joints[finger.Joints.Length-2].Bone.position).normalized;
                float Weight(BoneWeight w)=>(w.boneIndex0==index?w.weight0:0)+(w.boneIndex1==index?w.weight1:0)+(w.boneIndex2==index?w.weight2:0)+(w.boneIndex3==index?w.weight3:0);
                var candidates=Enumerable.Range(0,vertices.Length).Where(i=>Weight(weights[i])>=.99f).ToArray();
                float Projection(int i)=>Vector3.Dot(skin.transform.TransformPoint(vertices[i])-distal.position,axis);
                float min=candidates.Min(Projection),max=candidates.Max(Projection);cap=candidates.Where(i=>Projection(i)>=max-Mathf.Max(.000001f,(max-min)*.02f)).ToArray();
            }
            finally{Object.DestroyImmediate(mesh);}
            var f=typeof(Phase5Validation).GetMethod("Create",Flags).Invoke(null,new object[]{universal,null});rig=Get<Hand3DRig>(f,"rig");
            var adapter=rig.GetComponent<Hand3DPointInteractor>();skin=rig.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(s=>s.sharedMesh.vertexCount==872);mesh=new Mesh();
            try
            {
                for(int mask=0;mask<32;mask++)
                {
                    Call(f,"Mask",mask);
                    for(int step=0;step<4;step++)
                    {
                        Call(f,"Step",1f/60);skin.BakeMesh(mesh,true);var vertices=mesh.vertices;Vector3 center=Vector3.zero;
                        foreach(int vertex in cap)center+=skin.transform.TransformPoint(vertices[vertex]);center/=cap.Length;
                        float error=Vector3.Distance(center,adapter.FingertipPosition);maxTipError=Mathf.Max(error,maxTipError);Check(error<.0001f,"Animated fingertip diverged from its skinned distal cap: "+error);
                    }
                }
            }
            finally{Object.DestroyImmediate(mesh);}
        }
        static void Puzzle(bool universal)
        {
            var f=Create(universal);var bells=Enumerable.Range(0,4).Select(i=>MakeBell(f,f.center+Vector2.right*(i-1)*65)).ToArray();Bind(f,0,bells);
            var door=(DoorHandInteractable)typeof(Phase1Validation).GetMethod("Door",Flags).Invoke(null,new object[]{f.original,"Point puzzle door",f.center+Vector2.right*400,.7f,true,true});
            var puzzle=new GameObject("Original sequence logic").AddComponent<BellSequencePuzzle>();Set(puzzle,"requiredSequence",bells.ToList());Set(puzzle,"targetDoor",door);foreach(var bell in bells)Set(bell,"puzzle",puzzle);
            int solved=0;puzzle.OnSolved.AddListener(()=>solved++);
            void Strike(int index){Finish(f);Move(f,f.center+Vector2.right*(index-1)*65);Check(f.actions.TryExecute() && f.point.LastTarget==bells[index],"Puzzle bell contact failed");}
            Strike(1);Check(puzzle.NextExpectedIndex==0,"Wrong initial bell advanced puzzle");Strike(0);Check(puzzle.NextExpectedIndex==1,"First bell failed");Strike(2);Check(puzzle.NextExpectedIndex==0,"Wrong order failed to reset");
            for(int i=0;i<4;i++)Strike(i);Check(puzzle.IsSolved && solved==1 && (door.IsAutoOpening || door.IsOpen),"Original puzzle did not unlock/open door and emit event");Strike(0);Check(solved==1,"Solved puzzle event repeated");
        }
    }
}
