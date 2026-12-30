using UnityEngine;

namespace Echo
{
    public sealed partial class EchoWorld
    {
        private Material contact, ink, tile, glass, concrete, water;
        private Texture2D grain;
        private Shader finish;

        private void CreateMaterials()
        {
            font = Resources.Load<Font>("IMFellEnglish");
            ink = new Material(Resources.Load<Shader>("SignInk"));
            generated.Add(ink);
            contact = new Material(Resources.Load<Shader>("Contact"));
            generated.Add(contact);
            UpdateAtlas(font);
            Font.textureRebuilt += UpdateAtlas;
            finish = Resources.Load<Shader>("Annex");
            grain = new Texture2D(512, 512, TextureFormat.R8, true, true)
            {
                name = "Surface noise",
                filterMode = FilterMode.Trilinear,
                anisoLevel = 8
            };
            var pixels = new byte[512 * 512];
            new System.Random(615).NextBytes(pixels);
            grain.SetPixelData(pixels, 0);
            grain.Apply(true, true);
            generated.Add(grain);
            plaster = Surface("Nicotine white", 0xD1CDBC, 2);
            floor = Surface("Worn carpet", 0x828672, 1);
            ceiling = Surface("Mineral fibre", 0xADAFA4, 3);
            lamp = Surface("Prismatic glass", 0xF2FFF6, 4);
            trim = Surface("Patinated bronze", 0x51483B);
            wood = Surface("Veneer", 0x815739);
            paint = Surface("Enamel", 0x758171);
            metal = Surface("Filing steel", 0x53635E);
            dark = Surface("Bakelite", 0x222927);
            paper = Surface("Card stock", 0xE1D4AF);
            jade = Surface("Phosphor", 0x80EBBA, 4);
            tile = Surface("Glazed porcelain", 0x8EBFC1, 5);
            glass = Surface("Frosted glazing", 0xFFFFFF, 6);
            concrete = Surface("Damp concrete", 0x998F7F);
            water = Surface("Standing water", 0x315452, 7);
        }

        private void UpdateAtlas(Font changed)
        {
            if (changed == font && ink != null) ink.mainTexture = font.material.mainTexture;
        }

        private Material Surface(string label, int rgb, int kind = 0)
        {
            var material = new Material(finish) { name = label };
            material.SetColor("_Tint", new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255));
            material.SetTexture("_Grain", grain);
            material.SetFloat("_Kind", kind);
            generated.Add(material);
            return material;
        }

        private void Shadow(Transform room, Vector3 point, float width, float depth)
        {
            var shadow = GameObject.CreatePrimitive(PrimitiveType.Quad);
            shadow.name = "Contact shadow";
            shadow.transform.SetParent(room, false);
            shadow.transform.localPosition = point + Vector3.up * .006f;
            shadow.transform.localRotation = Quaternion.Euler(90, 0, 0);
            shadow.transform.localScale = new Vector3(width, depth, 1);
            shadow.GetComponent<Collider>().enabled = false;
            shadow.GetComponent<MeshRenderer>().sharedMaterial = contact;
        }

        private void Office(Transform room, int id)
        {
            foreach (int x in new[] { -2, 2 })
            foreach (int z in new[] { -2, 2 })
            {
                Box(room, "Recess", new Vector3(x, 2.985f, z), new Vector3(1.05f,.032f,.55f), dark, false);
                Box(room, "Diffuser", new Vector3(x, 2.962f, z), new Vector3(.99f,.018f,.49f), lamp, false);
            }
            for (int i = 0; i < 9; i++)
                Box(room, "Return grille", new Vector3(-.36f+i*.09f,2.984f,-1.75f),
                    new Vector3(.044f,.025f,.34f), trim, false);
            if (id == 0 || id == 1 || id == 2 || id == 3)
            {
                float side = id % 2 == 0 ? -1 : 1;
                Vector3 basePoint = new Vector3(side*2.24f,0,1.05f);
                Shadow(room, basePoint, 1.65f, 1.7f);
                Box(room,"Support",basePoint+Vector3.up*1.5f,new Vector3(.47f,3,.51f),plaster);
                Box(room,"Rubber base",basePoint+Vector3.up*.062f,new Vector3(.494f,.124f,.534f),dark,false);
            }
        }

        // The dry perimeter and the ramp-free entrance share the original exit socket.
        private void Pool(Transform root, RoomInstance room)
        {
            Transform hall = new GameObject("Municipal baths").transform;
            hall.SetParent(root, false);
            hall.localRotation = Quaternion.Euler(0,room.Cell.y > 0 ? 0 : 180,0);
            hall.localPosition = hall.localRotation * Vector3.back * 4;
            void Block(string name, float x, float y, float z, float width, float height, float length, Material mat, bool solid=false)
                => Box(hall,name,new Vector3(x,y,z),new Vector3(width,height,length),mat,solid);

            Block("Deck",0,-.15f,2,16,.3f,4,concrete,true);
            Block("Deck",0,-.15f,22,16,.3f,4,concrete,true);
            Block("Basin",0,-2.16f,12,10,.2f,16,tile,true);
            poolWater = Box(hall,"Pooled rain",new Vector3(0,-1.65f,12),new Vector3(9.9f,.015f,15.9f),water,false);
            Block("Far wall",0,3.5f,24,16,7.25f,.2f,concrete,true);
            Block("Gallery fascia",0,2.96f,23.29f,16,.34f,1.38f,concrete);
            Block("Handrail",0,4.01f,22.69f,16,.05f,.06f,metal);
            for (int i=-7;i<=7;i++)
                Block("Gallery railing",i,3.55f,22.69f,.039f,.93f,.04f,metal);
            for(int i=0;i<15;i++)
            {
                float x = i % 2 == 0 ? -6.1f : 6.1f;
                float z = 2.6f + i*1.3f;
                Block("Deck drain", x,.005f,z,.16f,.009f,.58f,dark);
                for (int j=0;j<6;j++)
                    Block("Grate",x,.011f,z-.25f+j*.1f,.155f,.009f,.021f,metal);
            }
            Block("Roof",0,7.1f,12,16,.2f,24,ceiling);
            Block("Entrance head",0,4.64f,0,16,4.8f,.16f,concrete,true);
            foreach (int sign in new[] {-1,1})
            {
                Block("Entrance return",sign*4.4f,1.125f,0,7.2f,2.25f,.16f,concrete,true);
                Block("Deck",sign*6.5f,-.15f,12,3,.3f,16,concrete,true);
                Block("Pool edge",sign*5.06f,-1,12,.2f,2,16,tile,true);
                Block("End tiles",0,-1,12+sign*8,10.2f,2,.2f,tile,true);
                Block("Coping",sign*5.1f,.035f,12,.39f,.07f,16,paper);
                Block("End coping",0,.035f,12+sign*8,10.6f,.07f,.38f,paper);
                Block("Outer wall",sign*8,3.5f,12,.2f,7,24,concrete,true);
                // A continuous rail keeps both walkways safe.
                Block("Rail",sign*5.14f,.93f,12,.055f,.06f,16.2f,metal);
                Block("Rail",0,.93f,12+sign*8,10.3f,.06f,.055f,metal);
                for (int i=0;i<=8;i++)
                {
                    Block("Stanchion",sign*5.14f,.47f,4+2*i,.048f,.94f,.048f,metal);
                    if(i<=4) Block("Stanchion",-4+i*2,.47f,12+sign*8,.048f,.94f,.048f,metal);
                }
                foreach (bool lateral in new[]{true,false})
                {
                    var guard=hall.gameObject.AddComponent<BoxCollider>();
                    guard.center=lateral ? new Vector3(sign*5,.5f,12) : new Vector3(0,.5f,12+sign*8);
                    guard.size=lateral ? new Vector3(.28f,1,16) : new Vector3(10.3f,1,.28f);
                }
            }
            for(int i=0;i<6;i++)
            {
                float z=2+i*4;
                Block("Light well",7.86f,3.4f,z,.05f,5.8f,3.9f,glass);
                Block("Concrete pier",7.72f,3.5f,z-2,.46f,7,.28f,concrete);
                Block("Transverse girder",0,6.67f,z-2,16,.52f,.29f,metal);
                Block("I-beam flange",0,6.39f,z-2,16,.07f,.46f,dark);
                for(int j=-1;j<=1;j++)
                {
                    Block("Mullion",7.8f,3.4f,z+j,.09f,5.83f,.053f,trim);
                    Block("Transom",7.79f,3.4f+j*1.45f,z,.09f,.055f,4,trim);
                }
                Block("Tiled apron",-7.86f,1.18f,z,.11f,2.36f,4,tile);
                Block("Service door",-7.76f,1.08f,z,.14f,2.16f,1.18f,dark);
                Block("Service panel",-7.68f,1.06f,z,.04f,2.04f,1.07f,metal);
                for(int j=0;j<12;j++)
                    Block("Radiator",7.64f,.34f,z-.55f+j*.1f,.26f,.5f,.066f,trim);
            }
            for (int lane=-2;lane<=2;lane++)
            {
                Block("Lane stripe",lane*2,-1,19.89f,.16f,2,.025f,dark);
                Block("Lane target",lane*2,-.48f,19.88f,.84f,.14f,.025f,dark);
            }
            for(int i=0;i<24;i++)
            {
                float x = (i*7 % 13)-6;
                float z = 1 + i*.93f;
                Block("Missing ceiling tile",x,6.989f,z,1,.02f,.85f,dark);
                Block("Exposed channel",x,6.956f,z,.033f,.044f,.85f,trim);
            }
            GameObject Pose(string name, float x, float y, float z, float w, float h, float l, Material mat, float yaw)
            {
                var piece = Box(hall,name,new Vector3(x,y,z),new Vector3(w,h,l),mat,false);
                piece.transform.localRotation = Quaternion.Euler(0,yaw,0);
                return piece;
            }
            // Puddles on the deck mirror the tall windows.
            Block("Rain puddle",6.9f,.004f,6.4f,1.5f,.012f,.9f,water);
            Block("Rain puddle",7.15f,.004f,14.2f,.9f,.012f,1.7f,water);
            Block("Rain puddle",-7.1f,.004f,10.4f,1.1f,.012f,1.4f,water);
            Block("Rain puddle",6.7f,.004f,2.8f,1.25f,.012f,.72f,water);
            // Decay: fallen tiles, rotted timber, abandoned fittings and loose porcelain.
            Pose("Fallen ceiling tile",-7.15f,.03f,7.2f,1.35f,.055f,.85f,ceiling,14);
            Pose("Fallen ceiling tile",-7.3f,.065f,7.35f,1.1f,.055f,.8f,ceiling,-9);
            Pose("Fallen ceiling tile",7.2f,.03f,18.6f,1.25f,.055f,.82f,ceiling,21);
            Pose("Fallen ceiling tile",-2.4f,-1.955f,12.6f,1.15f,.05f,.78f,ceiling,11);
            Pose("Driftwood plank",-7f,.075f,16.6f,.22f,.07f,1.9f,wood,28);
            Pose("Driftwood plank",7.05f,.06f,11.2f,.18f,.06f,1.4f,wood,-38);
            Pose("Broken bench slat",-6.9f,.16f,19.6f,.16f,.05f,1.6f,wood,72);
            Cylinder(hall,"Rusted pail",new Vector3(7.35f,.16f,8.4f),new Vector3(.28f,.16f,.28f),metal);
            Cylinder(hall,"Overturned pail",new Vector3(-7.2f,.14f,13.3f),new Vector3(.3f,.14f,.3f),dark);
            Block("Locker carcass",-7.45f,.62f,15.1f,.42f,1.24f,1.05f,metal);
            Block("Locker door",-7.2f,.5f,15.3f,.06f,1f,.9f,paint);
            Pose("Loose tile",5.3f,.05f,4.6f,.32f,.08f,.24f,tile,24);
            Pose("Loose tile",5.45f,.05f,4.35f,.26f,.07f,.3f,tile,-18);
            Pose("Loose tile",-5.4f,.05f,19.3f,.34f,.08f,.26f,tile,41);
            Block("Hanging cable",1.8f,5.4f,8.6f,.022f,3f,.022f,dark);
            Block("Hanging cable",3.1f,5.9f,13.4f,.022f,2f,.022f,dark);
            Block("Hanging cable",-1.2f,5.7f,17.2f,.022f,2.4f,.022f,dark);
            foreach (float ladderX in new[]{-2.4f,2.4f})
            {
                foreach (int rail in new[]{-1,1})
                    Block("Pool ladder",ladderX+rail*.21f,-.55f,4.14f,.05f,2f,.05f,trim);
                for (int rung=0;rung<5;rung++)
                    Block("Pool ladder rung",ladderX,.15f-rung*.38f,4.14f,.42f,.04f,.04f,trim);
            }
            var drainWall = SocketRoot(hall, RoomSocket.West, 7.7f);
            drainWall.localPosition += Vector3.forward * 3;
            poolDrain = Panel(drainWall, 0, "1 / DRAIN POOL", "PRESS TO DRAIN", "Drain the pool", () => game.PoolAction(0));
            var powerWall = SocketRoot(hall, RoomSocket.East, 7.6f);
            powerWall.localPosition += Vector3.forward * 21;
            poolPower = Panel(powerWall, 0, "2 / EXIT POWER", "PRESS TO OPEN EXIT", "Turn on the exit power", () => game.PoolAction(1));
            Text(hall,"DRAIN POOL  >  EXIT POWER  >  HOME",new Vector3(0,2.6f, .2f),.32f,new Color(.8f,1,.8f));
            var panel=SocketRoot(hall,RoomSocket.North,23.82f);
            poolExitLight = Box(panel,"Exit ready light",new Vector3(0,2.3f,-.2f),new Vector3(2.8f,.15f,.15f),jade,false);
            exit = Panel(panel,0,"DAWN ACCESS","SURFACE RELEASE","Leave the Annex",game.Finish);
            Text(panel,"MUNICIPAL   BATHS",new Vector3(0,4.5f,-.16f),.42f,new Color(.72f,.73f,.63f));
        }
    }
}
