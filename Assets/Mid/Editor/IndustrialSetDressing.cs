using System;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace DragonTreasure
{
    /// <summary>Builds the checkpoint, hydrolock and containment installation inside the original practice hangar.</summary>
    public static class IndustrialSetDressing
    {
        const string AssetRoot = "Assets/90_ThirdParty_ReadOnly/Industrial_Zone_Modular_Pack/";
        const string OutputRoot = "Assets/Mid/Materials/IndustrialSetDressing";
        const string Props = "Industrial_Zone_Props/";
        const string Factory = "Industrial_Zone_Factory_Set/";
        const string Walls = "Industrial_Zone_Tiles_And_Walls/";
        const string Fence = "Industrial_Zone_Factory_Old_Set/Factory_Old_Fence_Tile_With_Fence.prefab";
        static Transform root, power;
        static Material yellow, white, dark, cyan, red, steel, cladding;
        static TMP_FontAsset font;
        static int prefabCount, markingCount, lightCount, labelCount;
        static readonly Dictionary<string, GameObject> sources = new Dictionary<string, GameObject>();
        public static string LastBuildReport { get; private set; } = "Not built";

        public static void Build(Transform stage)
        {
            if (!stage) throw new ArgumentNullException(nameof(stage));
            var previous = stage.Find("Industrial_Staging");
            if (previous) UnityEngine.Object.DestroyImmediate(previous.gameObject);
            EnsureFolder(OutputRoot);
            prefabCount = markingCount = lightCount = labelCount = 0;
            sources.Clear();
            root = Group("Industrial_Staging", stage);
            power = Group("Industrial_PowerLights", root);
            yellow = FlatMaterial("Hazard_Yellow", new Color(1f, .60f, .035f));
            white = FlatMaterial("Lane_White", new Color(.69f, .75f, .77f));
            dark = CopyMaterial("Painted_Graphite", "Metal_Props", new Color(.045f, .065f, .078f));
            steel = CopyMaterial("Safety_Steel", "Metal_Props", new Color(.30f, .36f, .40f));
            cladding = CopyMaterial("Interior_Factory_Metal", "Building_Small_Factory", new Color(.78f, .82f, .85f));
            cyan = FlatMaterial("Hydrolock_Cyan", new Color(.07f, 1.65f, 2.2f));
            red = FlatMaterial("Alarm_Red", new Color(2f, .025f, .008f));
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Mid/Materials/Korean_CaptionFont.asset");
            BuildInteriorShell();
            BuildApproach();
            BuildCheckpoint();
            BuildHydrolock();
            BuildContainment();
            BuildOverhead();
            BuildFloorGuidance();
            SealHydrolock(stage);
            LastBuildReport = prefabCount + " original industrial prefabs, " + markingCount +
                " paint/sign/light housing meshes, " + labelCount + " labels, " + lightCount + " lights";
        }

        /// <summary>Only the water-covered doorway connects the two facility zones.</summary>
        public static void SealHydrolock(Transform stage)
        {
            var installation=stage.Find("Industrial_Staging");
            var bulkhead=installation?installation.Find("03_Hydrolock_Bulkhead_03"):null;
            if(!bulkhead)throw new InvalidOperationException("Hydrolock installation is missing.");
            var previous=bulkhead.Find("Hydrolock_SolidPartition");
            if(previous)UnityEngine.Object.DestroyImmediate(previous.gameObject);
            EnsureFolder(OutputRoot);
            cladding=AssetDatabase.LoadAssetAtPath<Material>(OutputRoot+"/Interior_Factory_Metal.mat");
            if(!cladding)throw new InvalidOperationException("Factory metal material is missing.");
            cladding.SetFloat("_Cull",0);cladding.doubleSidedGI=true;EditorUtility.SetDirty(cladding);
            var backing=CopyMaterial("Hydrolock_SolidSteel","Metal_Props",new Color(.10f,.14f,.17f));
            var seal=Group("Hydrolock_SolidPartition",bulkhead);

            // Water spans x +/-2.175 and y 0..4.8. The frame overlaps its edges
            // slightly, so no shoulder-width gap remains beside the water.
            for(int side=-1;side<=1;side+=2)
            {
                var center=new Vector3(side*6.545f,3.48f,13.20f);
                var size=new Vector3(8.81f,7.16f,.55f);
                SolidBox("Solid_Metal_Partition_"+side,seal,center,size,backing);
                MetalPanel("Partition_Front_"+side,seal,new Vector3(center.x,center.y,12.915f),new Vector3(size.x,size.y,.02f));
                MetalPanel("Partition_Back_"+side,seal,new Vector3(center.x,center.y,13.485f),new Vector3(size.x,size.y,.02f));
            }
            SolidBox("Solid_Above_WaterDoor",seal,new Vector3(0,5.93f,13.20f),new Vector3(4.28f,2.26f,.55f),backing);
            MetalPanel("DoorHeader_Front",seal,new Vector3(0,5.93f,12.915f),new Vector3(4.28f,2.26f,.02f));
            MetalPanel("DoorHeader_Back",seal,new Vector3(0,5.93f,13.485f),new Vector3(4.28f,2.26f,.02f));

            // The existing decorative tiles are single-sided sheets. Continuous
            // collision volumes follow the visible room envelope and stop a detour
            // through a side wall, over the roof, or around the rear of the room.
            CollisionBox("Room_Left_ContinuousWall",seal,new Vector3(-10.8f,3.48f,16.5f),new Vector3(.36f,7.16f,33.36f));
            CollisionBox("Room_Right_ContinuousWall",seal,new Vector3(10.8f,3.48f,16.5f),new Vector3(.36f,7.16f,33.36f));
            CollisionBox("Room_Rear_ContinuousWall",seal,new Vector3(0,3.48f,33),new Vector3(21.96f,7.16f,.36f));
            CollisionBox("Room_ContinuousCeiling",seal,new Vector3(0,7.04f,16.5f),new Vector3(21.96f,.24f,33.36f));

            for(int side=-1;side<=1;side+=2)
            {
                var jamb=bulkhead.Find("Hydrolock_Door_Jamb_"+side);
                if(jamb)
                {
                    float height=WorldBounds(jamb).size.y;
                    jamb.localScale=Vector3.Scale(jamb.localScale,new Vector3(1,4.8f/height,1));
                    CenterInStage(jamb,stage,new Vector3(side*2.32f,2.4f,12.88f));
                }
                var edge=bulkhead.Find("Door_Edge_Light_"+side);
                if(edge){edge.localPosition=new Vector3(side*2.115f,2.4f,12.86f);edge.localScale=new Vector3(.055f,4.8f,.06f);}
                var control=bulkhead.Find("Hydrolock_Control_"+side);
                if(control)CenterInStage(control,stage,new Vector3(side*4.5f,3.75f,12.75f));
                for(int i=0;i<8;i++)
                {
                    var mark=bulkhead.Find("Jamb_Hazard_"+side+"_"+i);
                    if(mark)mark.localPosition=new Vector3(side*2.65f,.35f+i*.57f,12.85f);
                }
            }
            var header=bulkhead.Find("Hydrolock_Load_Bearing_Header");
            if(header)CenterInStage(header,stage,new Vector3(0,4.98f,12.88f));
            foreach(Transform child in bulkhead)
                if(child.name.StartsWith("Sign_")){var p=child.localPosition;p.z=12.74f;child.localPosition=p;}
        }

        static void SolidBox(string name,Transform parent,Vector3 center,Vector3 size,Material material)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;
            go.transform.SetParent(parent,false);go.transform.localPosition=center;go.transform.localScale=size;
            go.GetComponent<Renderer>().sharedMaterial=material;
        }
        static void CollisionBox(string name,Transform parent,Vector3 center,Vector3 size)
        {
            var go=Group(name,parent);go.localPosition=center;
            go.gameObject.AddComponent<BoxCollider>().size=size;
        }
        static Bounds WorldBounds(Transform root)
        {
            var renderers=root.GetComponentsInChildren<Renderer>();
            Bounds b=renderers[0].bounds;for(int i=1;i<renderers.Length;i++)b.Encapsulate(renderers[i].bounds);return b;
        }
        static void CenterInStage(Transform item,Transform stage,Vector3 center)
        {item.position+=stage.TransformPoint(center)-WorldBounds(item).center;}

        static void BuildInteriorShell()
        {
            var p = Group("00_Enclosed_Factory_Metal_Interior", root);
            // Original industrial panels, including their mapped PBR surface, form an actual room.
            // The outer practice hangar is untouched and remains visible around this installation.
            for (int side = -1; side <= 1; side += 2)
            {
                for (int bay = 0; bay < 6; bay++)
                {
                    float z = 2.75f + bay * 5.5f;
                    MetalPanel("Interior_Metal_Side_" + side + "_" + bay, p,
                        new Vector3(side * 10.8f, 2.9f, z), new Vector3(5.5f, 5.8f, .20f), 90);
                    MetalPanel("Upper_Metal_Transom_" + side + "_" + bay, p,
                        new Vector3(side * 10.8f, 6.35f, z), new Vector3(5.5f, 1.1f, .20f), 90);
                    Put("Wall_Service_Cable_Tray_" + side + "_" + bay, Props + "Ramp_Construct_Tile.prefab", p,
                        new Vector3(side * 10.35f, 4.85f, z), new Vector3(5.3f, .14f, .40f), 90);
                    Put("Wall_Vent_Outlet_" + side + "_" + bay,
                        "Industrial_Zone_Factory_Old_Set/Factory_Old_Air_Condidion_Pipe_Outlet_Tile.prefab", p,
                        new Vector3(side * 10.40f, 3.8f, z + 1.0f), new Vector3(1.1f, 1.1f, .38f), side < 0 ? 90 : -90);
                    Paint("Wall_Low_Safety_Trim_" + side + "_" + bay,
                        new Vector3(side * 10.65f, .74f, z), new Vector3(.045f, .09f, 5.3f), yellow, p);
                }
                for (int post = 0; post <= 6; post++)
                    Put("Interior_Metal_Stanchion_" + side + "_" + post,
                        "Industrial_Zone_Construction_Set/Construction_Set_Girder.prefab", p,
                        new Vector3(side * 10.5f, 3.38f, post * 5.5f), new Vector3(.22f, 6.76f, .30f));
                Put("Low_Concrete_Service_Curb_" + side, Walls + "Wall_Concrete.prefab", p,
                    new Vector3(side * 10.48f, .17f, 16.5f), new Vector3(33, .34f, .44f), 90);
            }
            for (int column = 0; column < 4; column++)
                MetalPanel("Rear_Metal_Closure_" + column, p,
                    new Vector3(-8.1f + column * 5.4f, 3.45f, 33), new Vector3(5.4f, 6.9f, .24f));
            foreach (float z in new[] { 2f, 8f, 14f, 20f, 27f, 32f })
                Put("Interior_Ceiling_Portal_Beam_" + z, "Industrial_Zone_Construction_Set/Construction_Set_Girder.prefab", p,
                    new Vector3(0, 6.8f, z), new Vector3(21.6f, .24f, .28f));
            for (int bay = 0; bay < 6; bay++)
            {
                float z = 2.75f + bay * 5.5f;
                for (int strip = 0; strip < 3; strip++)
                    MetalPanel("Interior_Metal_Ceiling_" + bay + "_" + strip, p,
                        new Vector3(-7.2f + strip * 7.2f, 7.02f, z), new Vector3(7.2f, 5.5f, .12f), 0,
                        new Vector3(90, 0, 0));
                for (int side = -1; side <= 1; side += 2)
                {
                    Paint("Ceiling_Service_Light_Housing_" + bay + "_" + side,
                        new Vector3(side * 7.6f, 6.78f, z), new Vector3(.30f, .15f, 3.3f), dark, p);
                    Paint("Ceiling_Service_Light_Diffuser_" + bay + "_" + side,
                        new Vector3(side * 7.6f, 6.68f, z), new Vector3(.19f, .045f, 3.0f), white, p);
                }
            }
            Sign("SECURE PROCESSING FACILITY / 07", new Vector3(0, 6.3f, .45f), new Vector2(12, .55f), 4.1f, white, p);
        }

        static void MetalPanel(string name, Transform parent, Vector3 center, Vector3 size, float yaw = 0, Vector3? angles = null)
        {
            Transform panel = Put(name, Factory + "Factory_Wall_Tile.prefab", parent, center, size, yaw, angles, true);
            foreach (var renderer in panel.GetComponentsInChildren<Renderer>(true))
            {
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++) materials[i] = cladding;
                renderer.sharedMaterials = materials;
            }
        }

        static void BuildApproach()
        {
            var p = Group("01_Exterior_Inspection_Approach", root);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 3; i++)
                {
                    Put("Checkpoint_Jersey_" + side + "_" + i, Props + "Road_Blocker_01.prefab", p,
                        new Vector3(side * 5.7f, .60f, -6.7f + i * 2.8f), new Vector3(3.2f, 1.2f, .48f), side * 90f);
                    Put("Approach_Cone_" + side + "_" + i, Props + "Cone_Big.prefab", p,
                        new Vector3(side * 3.25f, .34f, -7f + i * 2.6f), new Vector3(.52f, .68f, .52f));
                }
                Put("Maintenance_Cable_Reel_" + side, Props + "Cable_Spool.prefab", p,
                    new Vector3(side * 8.8f, .85f, -3f), new Vector3(1.7f, 1.7f, 1.7f), side * 18f);
                Put("Approach_Pipe_Stock_" + side, Props + "Concrete_Pipe_Hirizontal_10m.prefab", p,
                    new Vector3(side * 9.2f, .9f, -6.3f), new Vector3(1.8f, 1.8f, 4.3f), 0);
            }
            Sign("RESTRICTED 07", new Vector3(-5.2f, 2.3f, -4.4f), new Vector2(3.6f, .65f), 3.5f, yellow, p);
            Sign("AUTHORIZED PERSONNEL ONLY", new Vector3(-5.2f, 1.85f, -4.4f), new Vector2(3.6f, .3f), 1.65f, white, p);
            Sign("D-07  /  LIVE SPECIMEN", new Vector3(5.6f, 2.1f, -3.8f), new Vector2(3.7f, .55f), 2.6f, yellow, p);
        }

        static void BuildCheckpoint()
        {
            var p = Group("02_Checkpoint_Inspection_Bays", root);
            for (int side = -1; side <= 1; side += 2)
            {
                MetalPanel("Inspection_Bay_Metal_Backwall_" + side, p,
                    new Vector3(side * 9.7f, 1.7f, 3.8f), new Vector3(4.4f, 3.4f, .32f), 90f);
                Put("Electrical_Control_Bank_" + side, Factory + "Factory_Small_El_Props.prefab", p,
                    new Vector3(side * 6.5f, 1.5f, 3.7f), new Vector3(2.7f, 2.8f, .36f));
                Put("Inspection_Shelf_" + side, Props + "Shelf_Big_1.prefab", p,
                    new Vector3(side * 8.0f, 1.26f, 6.6f), new Vector3(4.6f, 2.52f, 2.3f));
                Put("Inspection_Island_" + side, Props + "Road_Blocker_06.prefab", p,
                    new Vector3(side * 4.6f, .65f, 5.8f), new Vector3(1.2f, 1.3f, 1.2f), side * 15f);
                for (int i = 0; i < 4; i++)
                    Put("Inspection_Drum_" + side + "_" + i, Props + "Container_Small_Cylinder.prefab", p,
                        new Vector3(side * (6.8f + (i % 2) * 1.15f), .71f, 7.8f + (i / 2) * 1.2f),
                        new Vector3(.94f, 1.42f, .94f), i * 49f);
                Put("Bay_Mesh_Fence_" + side, Fence, p, new Vector3(side * 7.5f, 1.6f, 9.6f), new Vector3(6.4f, 3.2f, .30f));
                Put("Checkpoint_Spare_Cable_" + side, Props + "Cable_Spool.prefab", p,
                    new Vector3(side * 10.5f, .62f, 1.2f), new Vector3(1.24f, 1.24f, 1.24f));
                for (int j = 0; j < 2; j++)
                    Put("Control_Hydraulic_Line_" + side + "_" + j, Props + "Pipe_Tile_Long.prefab", p,
                        new Vector3(side * 10.1f, 3.5f + j * .35f, 6f), new Vector3(5.8f, .2f, .2f), 90f);
                Sign(side < 0 ? "SECURITY / 01" : "POWER CONTROL / 02", new Vector3(side * 6.5f, 3.25f, 3.48f),
                    new Vector2(3.4f, .55f), 2.7f, white, p);
                Paint("Control_Bay_Sill_" + side, new Vector3(side * 6.5f, 2.9f, 3.45f), new Vector3(3.1f, .055f, .045f), cyan, p);
            }
            Spot("Checkpoint_Cool_Fill", new Vector3(-6, 6.25f, .5f), new Vector3(0, 1.4f, 4.5f), new Color(.50f, .72f, 1), 42f, 18f);
            Spot("Checkpoint_Warm_Rim", new Vector3(7.8f, 6.25f, 7), new Vector3(-1f, 1.8f, 2), new Color(1, .63f, .34f), 40f, 18f);
        }

        static void BuildHydrolock()
        {
            var p = Group("03_Hydrolock_Bulkhead_03", root);
            for (int side = -1; side <= 1; side += 2)
            {
                // The water curtain and all three projectile trajectories stay inside this opening.
                MetalPanel("Hydrolock_Metal_Wing_" + side, p,
                    new Vector3(side * 6.75f, 2.6f, 13.55f), new Vector3(8.1f, 5.2f, .25f));
                Put("Hydrolock_Outer_Buttress_" + side, "Industrial_Zone_Construction_Set/Construction_Set_Column.prefab", p,
                    new Vector3(side * 10.4f, 3.2f, 13.15f), new Vector3(.45f, 6.4f, .65f));
                Put("Hydrolock_Door_Jamb_" + side, "Industrial_Zone_Construction_Set/Construction_Set_Girder.prefab", p,
                    new Vector3(side * 2.72f, 2.65f, 13.15f), new Vector3(.36f, 5.3f, .48f));
                Put("Hydrolock_Pressure_Reservoir_" + side, Props + "Liquid_Container_Horizontal_Small_Setup.prefab", p,
                    new Vector3(side * 7.5f, 1.28f, 11.15f), new Vector3(5.8f, 2.56f, 2.03f));
                Put("Hydrolock_Control_" + side, Factory + "Factory_Small_El_Props.prefab", p,
                    new Vector3(side * 4.5f, 3.75f, 13.18f), new Vector3(2.1f, 1.48f, .20f));
                for (int j = 0; j < 3; j++)
                    Put("Hydrolock_Riser_" + side + "_" + j, Props + "Pipe_Tile_Long.prefab", p,
                        new Vector3(side * (10.45f - j * .38f), 3.1f, 12.35f), new Vector3(5.7f, .22f, .22f), 0f, new Vector3(0, 0, 90));
                Paint("Door_Edge_Light_" + side, new Vector3(side * 2.49f, 2.6f, 12.98f), new Vector3(.07f, 5.05f, .06f), cyan, p);
                for (int i = 0; i < 8; i++)
                    Paint("Jamb_Hazard_" + side + "_" + i, new Vector3(side * 3.03f, .35f + i * .57f, 12.98f),
                        new Vector3(.32f, .20f, .035f), i % 2 == 0 ? yellow : dark, p, new Vector3(0, 0, side * 30f));
            }
            MetalPanel("Hydrolock_Upper_Metal_Bulkhead", p,
                new Vector3(0, 6.22f, 13.55f), new Vector3(21.6f, 1.65f, .28f));
            Put("Hydrolock_Load_Bearing_Header", "Industrial_Zone_Construction_Set/Construction_Set_Girder.prefab", p,
                new Vector3(0, 5.36f, 13.15f), new Vector3(5.9f, .36f, .55f));
            Sign("HYDROLOCK / 03", new Vector3(0, 6.17f, 13.12f), new Vector2(7.3f, .82f), 5.2f, white, p);
            Sign("PRESSURE SEAL  |  THREE SHOTS TO RELEASE", new Vector3(0, 5.61f, 13.10f), new Vector2(8.5f, .32f), 2f, yellow, p);
            Spot("Hydrolock_Cyan_Key", new Vector3(-3.8f, 6.35f, 10.7f), new Vector3(0, 2.5f, 13), new Color(.22f, .85f, 1), 38f, 14f);
            Spot("Hydrolock_Warm_Backlight", new Vector3(4.8f, 6.35f, 16), new Vector3(0, 2.1f, 13), new Color(1, .55f, .25f), 34f, 14f);
        }

        static void BuildContainment()
        {
            var p = Group("04_Specimen_D07_Containment", root);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int bay = 0; bay < 2; bay++)
                {
                    float z = 22f + bay * 6.1f;
                    Put("Cargo_Rack_" + side + "_" + bay, Props + "Shelf_Big_1.prefab", p,
                        new Vector3(side * 8.05f, 1.49f, z), new Vector3(5.5f, 2.98f, 2.75f));
                    for (int d = 0; d < 3; d++)
                        Put("Rack_Pressure_Drum_" + side + "_" + bay + "_" + d, Props + "Container_Small_Cylinder.prefab", p,
                            new Vector3(side * (7.2f + d * 1.15f), .65f + (d % 2) * 1.34f, z - .12f), new Vector3(.86f, 1.3f, .86f), d * 71f);
                }
                Put("Storage_White_Cargo_" + side, Props + (side < 0 ? "Container_01_White.prefab" : "Container_01_Yellow.prefab"), p,
                    new Vector3(side * 9.15f, 1.18f, 17.8f), new Vector3(4.5f, 2.36f, 2.6f), 90f);
                Put("Storage_Secondary_Tank_" + side, Props + "Liquid_Container_Horizontal_Small_Setup.prefab", p,
                    new Vector3(side * 8f, 1.1f, 31.2f), new Vector3(5.2f, 2.2f, 1.82f));
                for (int i = 0; i < 4; i++)
                {
                    // Side rails frame the animal, leaving the full front entry open.
                    Put("Containment_Safety_Rail_" + side + "_" + i, Props + "Railing_1.prefab", p,
                        new Vector3(side * 5.9f, .63f, 21.5f + i * 2.35f), new Vector3(2.35f, 1.26f, .2f), 90f);
                    Put("Elevated_Walkway_Rail_" + side + "_" + i, Props + "Railing_1.prefab", p,
                        new Vector3(side * 7.25f, 5.18f, 20.8f + i * 2.45f), new Vector3(2.45f, 1.2f, .17f), 90f);
                }
                for (int i = 0; i < 3; i++)
                {
                    Put("Elevated_Maintenance_Deck_" + side + "_" + i, Props + "Ramp_Plane_Top_Tile.prefab", p,
                        new Vector3(side * 8.05f, 4.5f, 22f + i * 3.25f), new Vector3(1.5f, .10f, 3.25f));
                    Put("Catwalk_Support_" + side + "_" + i, "Industrial_Zone_Construction_Set/Construction_Set_Girder.prefab", p,
                        new Vector3(side * 8.8f, 2.25f, 20.7f + i * 4.9f), new Vector3(.23f, 4.5f, .23f));
                }
                for (int i = 0; i < 3; i++)
                    Put("Containment_Cooling_Main_" + side + "_" + i, Props + "Pipe_Tile_Long.prefab", p,
                        new Vector3(side * 10.1f, 4.0f + i * .42f, 25f), new Vector3(13f, .28f, .28f), 90f);
                Sign(side < 0 ? "COOLANT / RETURN" : "SAMPLE STORAGE / 07", new Vector3(side * 8.9f, 3.55f, 21f), new Vector2(4.9f, .6f), 3.1f, white, p);
            }
            for (int i = 0; i < 4; i++)
                Put("Rear_Containment_Fence_" + i, Fence, p, new Vector3(-7.5f + i * 5f, 2.1f, 32.7f), new Vector3(5, 4.2f, .3f));
            Sign("SPECIMEN D-07", new Vector3(0, 6.17f, 31.8f), new Vector2(12, .9f), 5.8f, yellow, p);
            Sign("THERMAL CONTAINMENT  /  DO NOT APPROACH", new Vector3(0, 5.42f, 31.75f), new Vector2(12, .55f), 3.2f, white, p);
            Sign("VAULT ASSETS", new Vector3(-4.2f, 1.75f, 29.6f), new Vector2(3.3f, .50f), 3.1f, yellow, p);
            for (int i = 0; i < 14; i++)
            {
                float a = Mathf.Lerp(-145f, 145f, i / 13f) * Mathf.Deg2Rad;
                Vector3 pos = new Vector3(Mathf.Sin(a) * 6f, .027f, 25f + Mathf.Cos(a) * 6f);
                Paint("Containment_Broken_Ring_" + i, pos, new Vector3(1.2f, .018f, .16f), yellow, p, new Vector3(0, -a * Mathf.Rad2Deg, 0));
            }
            Spot("Containment_Cold_Key", new Vector3(-8, 6.35f, 21), new Vector3(0, 3.3f, 25), new Color(.48f, .72f, 1), 66f, 24f);
            Spot("Containment_Amber_Rim", new Vector3(8, 6.35f, 29), new Vector3(0, 3.0f, 24), new Color(1, .57f, .29f), 74f, 24f);
            Spot("Containment_Front_Readability", new Vector3(0, 6.2f, 18), new Vector3(0, 3.1f, 25), new Color(.72f, .83f, 1), 48f, 21f);
        }

        static void BuildOverhead()
        {
            var p = Group("05_Overhead_Utility_Spine", root);
            foreach (float z in new[] { 3.5f, 15.5f, 28.6f })
            {
                for (int j = 0; j < 2; j++)
                    Put("Overhead_Pressure_Pipe_" + z + "_" + j, Props + "Pipe_Tile_Long.prefab", p,
                        new Vector3(0, 6.0f + j * .38f, z + .55f), new Vector3(20.5f, .22f, .22f));
                Paint("Overhead_Practical_Housing_" + z, new Vector3(0, 6.62f, z - .1f), new Vector3(4.2f, .16f, .36f), dark, p);
                Paint("Overhead_Practical_Diffuser_" + z, new Vector3(0, 6.52f, z - .1f), new Vector3(3.8f, .055f, .24f), white, p);
                Spot("Ceiling_Practical_" + z, new Vector3(0, 6.35f, z), new Vector3(0, 0, z + 1), new Color(.72f, .82f, 1), 30f, 17f);
            }
            for (int side = -1; side <= 1; side += 2)
                for (int section = 0; section < 3; section++)
                    Put("Longitudinal_Utility_Pipe_" + side + "_" + section, Props + "Pipe_Tile_Long.prefab", p,
                        new Vector3(side * 5.8f, 6.35f, 5f + section * 10.7f), new Vector3(10.7f, .20f, .20f), 90f);
        }

        static void BuildFloorGuidance()
        {
            var p = Group("06_Floor_Paint_And_Wayfinding", root);
            for (int side = -1; side <= 1; side += 2)
            {
                Paint("Continuous_Safety_Lane_" + side, new Vector3(side * 2.9f, .026f, 11.3f), new Vector3(.10f, .018f, 37), yellow, p);
                for (int i = 0; i < 18; i++)
                    Paint("Segmented_Travel_Lane_" + side + "_" + i, new Vector3(side * 2.57f, .027f, -6f + i * 2.1f), new Vector3(.045f, .018f, .85f), white, p);
                for (int i = 0; i < 9; i++)
                    Paint("Gate_Stop_Hatching_" + side + "_" + i, new Vector3(side * (3.35f + i * .82f), .029f, 11.9f),
                        new Vector3(.27f, .020f, 1.25f), yellow, p, new Vector3(0, 35, 0));
            }
            for (int i = 0; i < 6; i++)
                Paint("Entry_Stop_Line_" + i, new Vector3(-2.25f + i * .9f, .028f, -.55f), new Vector3(.65f, .018f, .20f), white, p);
            Sign("STOP", new Vector3(0, .045f, -1.6f), new Vector2(2.7f, 1.0f), 6f, white, p, new Vector3(90, 0, 0), false);
            Sign("KEEP CLEAR", new Vector3(0, .045f, 10.9f), new Vector2(4.5f, .75f), 4.5f, yellow, p, new Vector3(90, 0, 0), false);
        }

        static Transform Put(string name, string relative, Transform parent, Vector3 center, Vector3 size, float yaw = 0f, Vector3? angles = null, bool alignPanel = false)
        {
            string path = AssetRoot + "Prefabs/" + relative;
            if (!sources.TryGetValue(path, out var source))
            {
                source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                sources[path] = source;
            }
            if (!source) throw new InvalidOperationException("Missing industrial prefab: " + path);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(source, parent);
            go.name = name;
            var tr = go.transform;
            tr.localPosition = Vector3.zero;
            tr.localRotation = Quaternion.identity;
            tr.localScale = Vector3.one;
            Bounds bounds = LocalBounds(tr);
            if (alignPanel)
            {
                // Preserve the source tile's broad UV face. Factory tiles can be authored flat in XZ.
                Quaternion align = Quaternion.identity;
                if (bounds.size.y <= bounds.size.x && bounds.size.y <= bounds.size.z) align = Quaternion.Euler(90, 0, 0);
                else if (bounds.size.x <= bounds.size.y && bounds.size.x <= bounds.size.z) align = Quaternion.Euler(0, 90, 0);
                var wrapper = Group(name + "_PanelFrame", parent);
                tr.SetParent(wrapper, false);
                tr.localRotation = align;
                tr = wrapper;
                bounds = LocalBounds(tr);
            }
            Vector3 scale = new Vector3(size.x / Mathf.Max(.001f, bounds.size.x), size.y / Mathf.Max(.001f, bounds.size.y), size.z / Mathf.Max(.001f, bounds.size.z));
            tr.localScale = scale;
            tr.localRotation = Quaternion.Euler(angles ?? new Vector3(0, yaw, 0));
            tr.localPosition = center - tr.localRotation * Vector3.Scale(bounds.center, scale);
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;
            prefabCount++;
            return tr;
        }

        static Bounds LocalBounds(Transform tr)
        {
            bool initialized = false;
            Bounds result = new Bounds(Vector3.zero, Vector3.one);
            foreach (var renderer in tr.GetComponentsInChildren<Renderer>(true))
            {
                Bounds b = renderer.localBounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    Vector3 point = tr.InverseTransformPoint(renderer.transform.TransformPoint(corner));
                    if (!initialized) { result = new Bounds(point, Vector3.zero); initialized = true; }
                    else result.Encapsulate(point);
                }
            }
            if (!initialized) throw new InvalidOperationException("Prefab has no visible bounds: " + tr.name);
            return result;
        }

        static void Spot(string name, Vector3 position, Vector3 aim, Color color, float intensity, float range)
        {
            var tr = Group(name, power);
            tr.localPosition = position;
            tr.localRotation = Quaternion.LookRotation(aim - position, Vector3.up);
            var light = tr.gameObject.AddComponent<Light>();
            light.type = LightType.Spot;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.spotAngle = 86;
            light.innerSpotAngle = 55;
            light.shadows = LightShadows.None;
            lightCount++;
        }

        static void Sign(string text, Vector3 position, Vector2 size, float fontSize, Material color, Transform parent, Vector3? rotation = null, bool board = true)
        {
            var tr = Group("Sign_" + text.Replace('/', '_').Replace('|', '_'), parent);
            tr.localPosition = position;
            tr.localRotation = Quaternion.Euler(rotation ?? Vector3.zero);
            if (board) Paint("Sign_Backplate", new Vector3(0, 0, .035f), new Vector3(size.x + .24f, size.y + .16f, .065f), dark, tr);
            var label = new GameObject("Label", typeof(TextMeshPro)).GetComponent<TextMeshPro>();
            label.transform.SetParent(tr, false);
            if (font) label.font = font;
            label.text = text;
            label.fontSize = fontSize;
            label.fontSizeMax = fontSize;
            label.fontSizeMin = fontSize * .72f;
            label.enableAutoSizing = true;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.enableWordWrapping = false;
            label.color = color.GetColor("_BaseColor");
            label.rectTransform.sizeDelta = size;
            label.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            labelCount++;
        }

        static void Paint(string name, Vector3 position, Vector3 size, Material material, Transform parent, Vector3? angles = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = size;
            go.transform.localRotation = Quaternion.Euler(angles ?? Vector3.zero);
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            markingCount++;
        }

        static Transform Group(string name, Transform parent)
        {
            var tr = new GameObject(name).transform;
            tr.SetParent(parent, false);
            return tr;
        }

        static Material FlatMaterial(string name, Color color)
        {
            string path = OutputRoot + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material) { material = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(material, path); }
            material.SetColor("_BaseColor", color);
            material.enableInstancing = true;
            return material;
        }

        static Material CopyMaterial(string name, string sourceName, Color color)
        {
            string path = OutputRoot + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                var source = AssetDatabase.LoadAssetAtPath<Material>(AssetRoot + "Models/Materials/" + sourceName + ".mat");
                material = source ? new Material(source) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", color);
            material.enableInstancing = true;
            return material;
        }

        static void EnsureFolder(string path)
        {
            var segments = path.Split('/');
            string current = segments[0];
            for (int i = 1; i < segments.Length; i++)
            {
                string next = current + "/" + segments[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, segments[i]);
                current = next;
            }
        }
    }
}
