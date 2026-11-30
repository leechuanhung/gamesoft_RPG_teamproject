using UnityEngine;

// The things in the inventory and the peddler's pack, coins from ghosts, walking from map to map, the ferry, the pass.
public static partial class JinaPlayChecks
{
    static void Items()
    {
        combat.Restart();
        // 효과음마다 소리 파일이 있다(보스의 공격 소리 포함).
        var files=(System.Collections.Generic.Dictionary<GameAudio.Sfx,string>)typeof(GameAudio).GetField("Files",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static).GetValue(null);
        foreach(GameAudio.Sfx sfx in System.Enum.GetValues(typeof(GameAudio.Sfx)))
            Check(files.ContainsKey(sfx) && Resources.Load<AudioClip>("JinaSound/"+files[sfx])!=null,"A sound for "+sfx);
        Check(System.Array.TrueForAll(JinaItems.All,i=>i.Icon!=null) && System.Array.TrueForAll(JinaItems.ForSale,i=>i.price>0),"Every item has its icon, and what is sold its price");
        var bag=JinaItems.Inventory; var ui=bag.GetComponent<InventoryUI>(); var wallet=combat.Tavern.wallet;
        Check(bag!=null && ui!=null && bag.Slots.Count==0,"The inventory starts empty");

        // Each effect on its own.
        string said;
        var misut=JinaItems.Get("misutgaru");
        Check(!misut.Use(combat,out said) && combat.PlayerHealth==Combat.MaxPlayerHealth,"Food is kept at full health");
        Set(combat,"<PlayerHealth>k__BackingField",10);
        Check(JinaItems.Get("cheongsimhwan").Use(combat,out said) && combat.PlayerHealth==90,"Cheongsimhwan heals eighty");
        // Levelled up, food heals past the base hundred, up to the new maximum, and only then is kept.
        Set(combat,"<Level>k__BackingField",11); Set(combat,"<PlayerHealth>k__BackingField",97);
        Check(combat.MaxHealth==150 && misut.Use(combat,out said) && combat.PlayerHealth==97+misut.amount,"Food heals from the current health");
        Set(combat,"<PlayerHealth>k__BackingField",140);
        Check(misut.Use(combat,out said) && combat.PlayerHealth==150 && !misut.Use(combat,out said),"Food tops up to the levelled maximum, then is kept");
        Set(combat,"<Level>k__BackingField",1);
        Set(combat,"<PlayerHealth>k__BackingField",Combat.MaxPlayerHealth);
        combat.AddArrows(-12);
        Check(JinaItems.Get("arrows").Use(combat,out said) && combat.Arrows==ShopRules.MaxArrows-7,"An arrow bundle refills the quiver");
        Check(JinaItems.Get("ward").Use(combat,out said) && combat.Warded && !JinaItems.Get("ward").Use(combat,out said),"One ward charm at a time");
        Set(combat,"invulnerableUntil",0f); combat.HurtPlayer();
        Check(combat.PlayerHealth==Combat.MaxPlayerHealth && !combat.Warded && combat.WardBrokeAt>=0,"The ward takes the blow");
        Check(JinaItems.Get("jipsin").Use(combat,out said) && combat.player.Hasted,"Straw sandals quicken him");
        combat.player.HasteUntil=0;

        // Bought from the peddler into the inventory, then used from it.
        int coins=wallet.Coins;
        combat.Peddler.Purchase(JinaItems.Get("jumeokbap"));
        Check(wallet.Coins==coins-7 && bag.GetQuantity(JinaItems.Get("jumeokbap"))==1,"The peddler sells into the inventory");
        Set(ui,"selected",0); ui.UseSelected();
        Check(bag.GetQuantity(JinaItems.Get("jumeokbap"))==1,"Using food at full health keeps it");
        Set(combat,"<PlayerHealth>k__BackingField",30); ui.UseSelected();
        Check(combat.PlayerHealth==70 && bag.Slots.Count==0,"Using it heals and empties the slot");
        Set(wallet,"<Coins>k__BackingField",2); combat.Peddler.Purchase(JinaItems.Get("cheongsimhwan"));
        Check(wallet.Coins==2 && bag.Slots.Count==0,"No sale without the coins");
        combat.FindCoins(Camp.CoinsPerGhost);
        Check(wallet.Coins==2+Camp.CoinsPerGhost,"Ghosts leave coins");
        combat.Peddler.Purchase(JinaItems.Get("misutgaru"));
        combat.Restart();
        Check(bag.Slots.Count==0 && !combat.Warded && wallet.Coins==30,"Restart empties the bag and the charms");
    }

    static void MapChecks()
    {
        combat.Restart();
        var maps=combat.Maps; var view=Camera.main.GetComponent<View>(); var player=combat.player.transform;
        var cam=Camera.main; float half=cam.orthographicSize*cam.aspect;
        View.Shake(0,.01f);   // an earlier check's shake would push the camera off
        Check(Maps.All.Length==14 && Maps.Index(WorldBuilder.Spawn.x)==2 && Maps.Index(-50)==0 && Maps.Index(40)==3 && Maps.Index(90)==4 && Maps.Index(130)==5 && Maps.Index(170)==6 && Maps.Index(220)==7 && Maps.Index(WorldBuilder.GoalX)==13,"Fourteen maps, the village where he starts");
        Check(maps.Current==2 && !maps.Travelling,"He starts in the village");
        Call(view,"LateUpdate");
        Check(cam.transform.position.x+half<=WorldBuilder.ForestStart+.01f,"The camera stays inside the village");

        // Walking off the right edge: black closes, the forest is shown, black opens, his name card.
        player.position=new Vector3(WorldBuilder.ForestStart+Maps.Margin+.1f,player.position.y,0);
        Call(maps);
        Check(maps.Travelling && maps.Current==2,"Leaving the village begins the change");
        Check(!maps.Shows(WorldBuilder.ForestStart),"The dokkaebi cannot notice him before the forest is on screen");
        Set(maps,"<LeftAt>k__BackingField",Time.time-Maps.FadeOut-.01f); Call(maps);
        Check(maps.Current==3 && maps.Cover>.99f,"Behind the black the forest takes over");
        Call(view,"LateUpdate");
        Check(cam.transform.position.x-half>=WorldBuilder.ForestStart-.01f,"The camera shows only the forest");
        Set(maps,"<LeftAt>k__BackingField",Time.time-Maps.FadeOut-Maps.FadeIn-.02f);
        Set(maps,"<EnteredAt>k__BackingField",Time.time-Maps.FadeIn-.01f); Call(maps);
        Check(!maps.Travelling && maps.Cover==0 && maps.Shows(WorldBuilder.ForestStart),"The black lifts on the forest");
        Capture("map-forest-edge",cam.transform.position,5.5f);

        // Walking back the other way.
        player.position=new Vector3(WorldBuilder.ForestStart-Maps.Margin-.1f,player.position.y,0);
        Call(maps); Set(maps,"<LeftAt>k__BackingField",Time.time-Maps.FadeOut-.01f); Call(maps);
        Check(maps.Current==2,"And back into the village");
        combat.Restart();
        Check(maps.Current==2 && !maps.Travelling,"Restart returns to the village map");
    }

    static void CheckFerry()
    {
        combat.Restart();
        var ferry=combat.Ferry; var boat=ferry.Boat; var player=combat.player.transform;
        var elderGone=new QuestProgress(); elderGone.SacrificeElder();
        elderGone.Resolve(false);
        Check(Ferry.Lines(elderGone)[0].Contains("노인장"),"The ferryman speaks of the elder if he fell");
        var slain=new QuestProgress(); slain.Resolve(false);
        var purified=WithCharm(new QuestProgress()); purified.Resolve(true);
        Check(string.Join("",Ferry.Lines(slain)).Contains("쓰러뜨렸") && string.Join("",Ferry.Lines(purified)).Contains("달래"),"He knows how the forest was quieted");
        foreach(var q in new[]{slain,purified,elderGone}) Check(!string.Join("",Ferry.Lines(q)).Contains("약속") && !string.Join("",Ferry.Lines(q)).Contains("못 띄우오"),"He never speaks as if the forest were still troubled");

        // Thorns bar the forest's end until the dokkaebi is dealt with, then wither; a restart grows them back.
        var thorns=GameObject.Find("숲 끝 가시덤불");
        Physics2D.SyncTransforms();
        Check(ferry.ThornsShut && !combat.EnemyDefeated && Physics2D.Raycast(new Vector2(WorldBuilder.FerryStart-2,.2f),Vector2.right,3,1<<8).collider==thorns.GetComponent<BoxCollider2D>(),"Thorns block the way to the ferry");
        Capture("thorns",new Vector3(WorldBuilder.FerryStart-6,2,-10),5.5f);
        Set(combat,"<EnemyHealth>k__BackingField",0); Call(ferry);
        Check(!ferry.ThornsShut && ferry.ClearedAt>=0,"The dokkaebi slain, the thorns no longer block");
        Set(ferry,"<ClearedAt>k__BackingField",Time.time-Ferry.WitherLength-.01f); Call(ferry);
        Check(!thorns.GetComponent<SpriteRenderer>().enabled,"And they wither away");
        combat.Restart();
        Check(ferry.ThornsShut && thorns.GetComponent<SpriteRenderer>().enabled && ferry.ClearedAt<0,"Restart grows the thorns back");
        Set(combat,"<EnemyHealth>k__BackingField",0); Call(ferry);
        var ferryman=GameObject.Find("뱃사공").GetComponent<JinaActorVisual>();
        Check(Picture(ferryman).sprite.name==JinaArt.Ferryman && Picture(ferryman).color==Color.white,"The ferryman is drawn, untinted");

        // Talking holds the game, page by page.
        player.position=new Vector3(WorldBuilder.Ferryman.x+1,player.position.y,0);
        Check(ferry.Near,"Near the ferryman");
        ferry.Open();
        Check(ferry.IsOpen && combat.Paused && !combat.player.CanMove,"Talking to the ferryman holds the game");
        Set(ferryman,"last",ferryman.transform.position); ferryman.Refresh();
        Check(Picture(ferryman).flipX,"He turns to the seonbi");
        for(int i=0,n=Field<string[]>(ferry,"lines").Length;i<n;i++) ferry.Next();
        Check(!ferry.IsOpen && combat.player.CanMove,"The talk ends after the last line");
        Capture("ferry-bank",new Vector3(WorldBuilder.Ferryman.x+3,1,-10),5.5f);

        // The boat waits at the near bank until he is on this map, then crosses.
        player.position=new Vector3(WorldBuilder.Spawn.x,player.position.y,0);
        Call(boat,"FixedUpdate");
        Check(!ferry.PlayerHere && boat.Velocity==Vector2.zero,"The boat waits while he is away");
        player.position=new Vector3(WorldBuilder.Ferryman.x+1,player.position.y,0);
        Call(boat,"FixedUpdate");
        Check(ferry.PlayerHere && boat.Velocity.x>0,"With him here it sets out for the far bank");
        Capture("ferry-river",new Vector3(90,1,-10),5.5f);
        CheckRiverFx(boat);

        // Falling into the river hurts and puts him back on the nearer bank.
        player.position=new Vector3(WorldBuilder.RiverLeft+4,-2,0);
        Set(combat,"invulnerableUntil",0f); ferry.Splash();
        Check(combat.PlayerHealth==Combat.MaxPlayerHealth-Combat.MonsterAttack && player.position.x<WorldBuilder.RiverLeft && ferry.SplashAt>=0,"The river hurts and returns him to the bank");
        // Water ghosts: tinted blue, rise again each time he comes back, and the tenth felled frees the keepsake.
        combat.Restart();
        var river=combat.River; var bag=JinaItems.Inventory;
        Check(river.mobs.Count==4 && river.mobs[0].visual.tint!=Color.white && combat.Camp.mobs[0].visual.tint==Color.white,"Four water ghosts, drawn blue");
        for(int round=0;round<4;round++)
        {
            player.position=new Vector3(WorldBuilder.Spawn.x,player.position.y,0); Call(river);
            player.position=new Vector3(WorldBuilder.Ferryman.x,player.position.y,0); Call(river);
            Check(river.Remaining==4,"The water ghosts rise again on coming back, round "+round);
            foreach(var m in river.mobs) if(combat.RiverFelled<Combat.KeepsakeAt) river.Hit(m,Camp.GhostHealth+m.defense);
        }
        Check(combat.RiverFelled==Combat.KeepsakeAt && bag.GetQuantity(JinaItems.Keepsake)==1 && combat.KeepsakeFreedAt>=0,"The tenth frees the drowned mother's keepsake");
        string kept; Check(!JinaItems.Keepsake.Use(combat,out kept) && bag.GetQuantity(JinaItems.Keepsake)==1,"The keepsake is kept, not spent");
        river.Hit(river.mobs[2],Camp.GhostHealth+river.mobs[2].defense);
        Check(bag.GetQuantity(JinaItems.Keepsake)==1,"Only one keepsake a run");
        Capture("river-ghosts",new Vector3(90,1,-10),5.5f);
        combat.Restart();
        Check(combat.RiverFelled==0 && bag.GetQuantity(JinaItems.Keepsake)==0,"Restart starts the count again");
        Check(!ferry.IsOpen && ferry.SplashAt<0 && Mathf.Abs(boat.transform.position.x-Ferry.BoatLeft)<.01f,"Restart brings the boat back to the near bank");
    }

    static void CheckRiverFx(FerryBoat boat)
    {
        var ambience=combat.Ambience;
        var flags=System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var waters=new System.Collections.Generic.List<SpriteRenderer>();
        int surfaceCount=0, deepCount=0;
        foreach(var mark in Object.FindObjectsOfType<WorldArt>())
        {
            bool surface=mark.art=="water";
            if(!surface && mark.art!="river_deep") continue;
            var art=mark.GetComponent<SpriteRenderer>();
            Check(art.sortingLayerID==0 && art.sortingOrder==(surface ? WorldBuilder.RiverSurfaceOrder : WorldBuilder.RiverDeepOrder),
                "The baked river uses the updated sorting order");
            waters.Add(art);
            if(surface) surfaceCount++; else deepCount++;
        }
        Check(surfaceCount==5 && deepCount==1,"The scene has five surface tiles and one deep river strip");
        var river=typeof(MapAmbience).GetMethod("StepRiver",flags);
        var shimmer=Field<SpriteRenderer[]>(ambience,"shimmer");
        float t=Time.time;
        JinaFx.Clear();
        foreach(var art in shimmer)
            Check(!art.transform.IsChildOf(Camera.main.transform),"River reflections are anchored in world space");
        river.Invoke(ambience,new object[]{t,false});
        Check(!shimmer[0].enabled && BossFxCount("ring")==0,"River ambience is scoped to the ferry map");
        river.Invoke(ambience,new object[]{t,true});
        var start=shimmer[0].transform.position;
        river.Invoke(ambience,new object[]{t+1,true});
        var end=shimmer[0].transform.position;
        Check(end.x!=start.x && end.y==start.y && end.y<WorldBuilder.RiverSurface,"Water reflections move horizontally below the surface");
        Check(BossFxCount("ring")==2,"River ambience emits two overlapping ripples");
        river.Invoke(ambience,new object[]{t+1.1f,true});
        Check(BossFxCount("ring")==2,"River ripples are throttled");

        var wake=typeof(FerryBoat).GetMethod("Wake",flags);
        float centre=(WorldBuilder.RiverLeft+WorldBuilder.RiverRight)/2;
        var original=(Vector2)boat.transform.position;
        var boatArt=boat.GetComponent<SpriteRenderer>();
        var playerArt=Field<SpriteRenderer>(combat.player.GetComponent<SeonbiVisual>(),"body");
        foreach(float direction in new[]{1f,-1f})
        {
            boat.Moor(new Vector2(centre,original.y));
            JinaFx.Clear();
            wake.Invoke(boat,new object[]{centre,0f,0f});
            Check(BossFxCount("ring")==0,"The moored boat emits no wake");
            wake.Invoke(boat,new object[]{centre,direction*.61f,Ferry.BoatSpeed});
            Check(BossFxCount("ring")==3,"A moving ferry creates two bow ripples and a trailing wake");
            foreach(var art in Object.FindObjectsOfType<SpriteRenderer>())
            {
                if(!art.enabled || art.sprite==null || !art.sprite.name.StartsWith("20_Fx/ring_")) continue;
                bool bow=Mathf.Abs(art.transform.position.y-(WorldBuilder.RiverSurface-.29f))>.04f;
                float side=Mathf.Sign(art.transform.position.x-centre);
                Check(side==(bow ? direction : -direction),"The wake reverses with the ferry");
                Check(art.sortingOrder<boatArt.sortingOrder && art.sortingOrder<playerArt.sortingOrder,"Ripples are below the hull and the player");
            }
            wake.Invoke(boat,new object[]{centre,0f,0f});
            Check(BossFxCount("ring")==3,"Stopping allows the current wake to fade without adding ripples");
        }
        Capture("ferry-wake",new Vector3(centre,1,-10),5.5f);
        try
        {
            foreach(var art in waters) art.sortingOrder=art.sortingOrder==WorldBuilder.RiverSurfaceOrder ? 6 : 5;
            Capture("ferry-wake-old-order",new Vector3(centre,1,-10),5.5f);
        }
        finally
        {
            foreach(var art in waters) art.sortingOrder=art.sortingOrder==6 ? WorldBuilder.RiverSurfaceOrder : WorldBuilder.RiverDeepOrder;
        }
        JinaFx.Clear();
        JinaFx.RiverRipple(WorldBuilder.RiverRight-.05f,WorldBuilder.RiverSurface-.14f,.2f,.3f,.5f,1);
        Check(BossFxCount("ring")==0,"A ripple cannot grow across the river bank");
        boat.Moor(original);
    }

    static void Pass()
    {
        combat.Restart();
        var pass=combat.Pass; var player=combat.player.transform;
        float s0=WorldBuilder.PassStart;
        Check(WorldBuilder.Top(s0+5)==-.5f && WorldBuilder.Top(s0+15)==1f && WorldBuilder.Top(WorldBuilder.ShrineX)==2.5f && WorldBuilder.Top(WorldBuilder.GoalX)==-.5f && WorldBuilder.Top(130)==-.5f,"The pass climbs to the shrine and comes down to the road");

        CheckRollingDust(pass, s0+5);

        // A boulder rolls down toward him, drops off a step, and hits him unless he backsteps.
        var rock=pass.Spawn(WorldBuilder.RockStart);
        float x0=rock.art.transform.position.x;
        pass.Step(.05f);
        Check(rock.art.transform.position.x<x0,"Boulders roll downhill");
        rock.art.transform.position=new Vector3(s0+18.2f,WorldBuilder.Top(s0+18.2f)+MountainPass.Radius,0);
        pass.Step(.1f);
        Check(rock.art.transform.position.y<2.5f+MountainPass.Radius && rock.art.transform.position.y>1f+MountainPass.Radius,"Off a step it falls");
        player.position=new Vector3(s0+8,.3f,0); Physics2D.SyncTransforms();
        rock.art.transform.position=new Vector3(s0+8.3f,WorldBuilder.Top(s0+8)+MountainPass.Radius,0);
        Set(combat.player,"dodgeUntil",Time.time+1); Set(combat,"invulnerableUntil",0f);
        pass.Step(0);
        Check(combat.PlayerHealth==Combat.MaxPlayerHealth,"Backstepping slips through a boulder");
        Set(combat.player,"dodgeUntil",0f);
        pass.Step(0);
        Check(combat.PlayerHealth==Combat.MaxPlayerHealth-Combat.MonsterAttack,"A boulder hits him");
        Capture("pass-boulder",new Vector3(s0+14,2,-10),5.5f);

        // The shrine: a stone on the cairn restores him, once.
        player.position=new Vector3(WorldBuilder.ShrineX,WorldBuilder.Top(WorldBuilder.ShrineX)+.8f,0);
        Set(combat,"<PlayerHealth>k__BackingField",2);
        Check(pass.NearShrine && pass.UseShrine() && combat.PlayerHealth==Combat.MaxPlayerHealth,"The shrine restores him");
        Set(combat,"<PlayerHealth>k__BackingField",2);
        Check(!pass.UseShrine() && combat.PlayerHealth==2,"Only once a run");
        Capture("pass-shrine",new Vector3(WorldBuilder.ShrineX-2,2,-10),5.5f);
        Capture("pass-road",new Vector3(s0+40,2,-10),5.5f);
        combat.Restart();
        Check(!pass.ShrineUsed && pass.rocks.Count==0,"Restart clears the boulders and the shrine");
    }

    static void CheckRollingDust(MountainPass pass, float x)
    {
        JinaFx.Clear();
        var rock=pass.Spawn(x);
        var start=rock.art.transform.position;
        pass.Step(0);
        Check(BossFxCount("dust")==0,"A stopped boulder emits no dust");
        pass.Step(.12f);
        var current=rock.art.transform.position;
        Check(BossFxCount("dust")==1 && RollingDustX()>current.x,"A leftward boulder emits dust to its right");
        pass.Step(.12f);
        Check(BossFxCount("dust")==2,"The boulder continues to emit as it rolls");
        pass.Step(0);
        Check(BossFxCount("dust")==2,"Stopping keeps existing dust without adding more");
        pass.ClearRocks();

        // The course runs leftward. Drive the same dust sampler with rightward travel.
        var trail=typeof(MountainPass).GetMethod("TrailDust",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
        JinaFx.Clear();
        trail.Invoke(null,new object[]{new MountainPass.Rock(),start,start+Vector3.right*.5f});
        int slow=BossFxCount("dust");
        Check(slow==1 && RollingDustX()<start.x+.5f,"A rightward boulder emits dust to its left");
        JinaFx.Clear();
        trail.Invoke(null,new object[]{new MountainPass.Rock(),start,start+Vector3.right*1.1f});
        Check(BossFxCount("dust")>slow,"More travel in a step emits dust more frequently");
        JinaFx.Clear();
        trail.Invoke(null,new object[]{new MountainPass.Rock(),start,start+new Vector3(1.1f,1,0)});
        Check(BossFxCount("dust")==0,"An airborne boulder does not emit ground dust");
    }

    static float RollingDustX()
    {
        foreach(var art in Object.FindObjectsOfType<SpriteRenderer>())
            if(art.enabled && art.sprite!=null && art.sprite.name.StartsWith("20_Fx/dust_"))
                return art.transform.position.x;
        throw new System.InvalidOperationException("Expected one rolling dust sprite");
    }

    static void CheckKongVillage()
    {
        combat.Restart();
        var kong=combat.Kong; var player=combat.player.transform; var W=KongVillage.Who.Kongjwi;
        foreach(var name in new[]{"콩쥐","팥쥐","아낙","나무꾼"})
        {
            var v=GameObject.Find(name).GetComponent<JinaActorVisual>(); v.Refresh();
            Check(Picture(v).sprite!=null && Picture(v).sprite.name.StartsWith("16_Kong/") && Picture(v).color==Color.white,name+" is drawn");
        }
        Check(KongVillage.Lines(W,false,false,false,false,false,false)[2].Contains("잔치")
            && System.Array.Exists(KongVillage.Lines(KongVillage.Who.Anak,false,false,false,false,false,false),l=>l.Contains("천벌"))
            && KongVillage.Lines(KongVillage.Who.Patjwi,false,false,false,false,true,false,false,true)[0].Contains("비녀"),"Kongjwi invites, the wife curses Patjwi, Patjwi knows her mother's hairpin");
        // The hairpin: never at their first meeting, and once said, not again the morning after.
        var P=KongVillage.Who.Patjwi;
        Check(!string.Join("",KongVillage.Lines(P,false,false,false,false,true,false)).Contains("비녀"),"A stranger first: no word of the hairpin at their first meeting");
        Check(!string.Join("",KongVillage.Lines(P,false,false,false,false,true,true,false,true,true)).Contains("비녀")
            && string.Join("",KongVillage.Lines(P,false,false,false,false,true,true,false,true,false)).Contains("비녀"),"In the morning she only speaks of it if she has not before");

        // The scene: Patjwi shoves Kongjwi while he is near.
        player.position=new Vector3(WorldBuilder.Kongjwi.x-4,player.position.y,0);
        Set(kong,"nextScene",0f); Call(kong);
        Check(kong.SceneAt>=0 && kong.SceneLine==0,"Patjwi starts on Kongjwi when he comes near");
        Set(kong,"<SceneAt>k__BackingField",Time.time-1f); Call(kong,"LateUpdate");
        Check(GameObject.Find("콩쥐").transform.position.x<WorldBuilder.Kongjwi.x-.3f,"Kongjwi is shoved back");
        Capture("kong-scene",new Vector3(WorldBuilder.Kongjwi.x-1,1,-10),3);
        Capture("kong-village",new Vector3(130,2,-10),5.5f);

        // Before the night there is nothing to find: the crocks stay shut and the paper is not there yet.
        var paper=GameObject.Find("잔치 명단")??null; var stay=combat.Stay;
        Check(paper==null,"No paper by the crocks before the night");
        kong.ExamineCrocks();
        Check(!kong.SawCrocks,"He will not open another house's crocks yet");
        // Patjwi and Kongjwi never repeat themselves between the evening and the morning, and Patjwi never says it outright.
        foreach(var who in new[]{W,KongVillage.Who.Patjwi})
        {
            var before=KongVillage.Lines(who,false,false,false,false,false,false); var after=KongVillage.Lines(who,false,false,false,false,false,true);
            Check(System.Array.TrueForAll(before,l=>System.Array.IndexOf(after,l)<0),"Nothing said twice before and after the night");
        }
        Check(!string.Join("",KongVillage.Lines(KongVillage.Who.Patjwi,false,false,false,false,false,true)).Contains("요괴"),"Patjwi only hints");
        kong.Open(KongVillage.Who.Patjwi); for(int i=0,n=Field<string[]>(kong,"lines").Length;i<n;i++) kong.Next();
        Check(!kong.HeardPatjwi,"Before the night she lets nothing slip");

        // Meeting Kongjwi is only meeting her; once he has met everyone and goes back to her, she offers a bed, Patjwi
        // objects, one look ends it.
        kong.Open(W); Check(kong.IsOpen && combat.Paused && kong.Portrait=="kongjwi" && JinaArt.Portrait("kongjwi")!=null,"Talking to Kongjwi holds the game, with her portrait");
        for(int i=0;i<3;i++) kong.Next();
        Check(!kong.Invited && !stay.Playing && !kong.ReadyForNight,"Their first talk is only a greeting");
        kong.Open(W); for(int i=0,n=Field<string[]>(kong,"lines").Length;i<n;i++) kong.Next();
        Check(!kong.Invited && !stay.Playing,"Until he has met the village she lets him look round");
        foreach(var who in new[]{KongVillage.Who.Anak,KongVillage.Who.Namu}) { kong.Open(who); for(int i=0,n=Field<string[]>(kong,"lines").Length;i<n;i++) kong.Next(); }
        Check(kong.ReadyForNight && !stay.Playing,"Everyone met; nothing starts until he goes back to her");
        kong.Open(W); Check(Field<string[]>(kong,"lines")[1].Contains("하늘"),"She notices the sky going red");
        for(int i=0,n=Field<string[]>(kong,"lines").Length;i<n;i++) kong.Next();
        Check(kong.Invited && stay.Now==KongNightStay.Phase.Evening && combat.Paused && !combat.player.CanMove,"Her invitation leads into the evening scene");
        Check(combat.Hud.Hidden,"The HUD steps aside for it");
        foreach(var part in KongNightStay.Evening) Check(JinaArt.Portrait(part.portrait)!=null,"Evening portrait "+part.portrait);
        var evening=KongNightStay.Evening;
        Check(evening[0].who==W && evening[0].line.Contains("묵고") && evening[1].who==KongVillage.Who.Patjwi && evening[1].line.Contains("외간")
            && evening[3].portrait=="kongjwi_stare" && evening[3].line=="……" && evening[5].line.Contains("자고 가든지"),"She asks, Patjwi shouts, Kongjwi stares, Patjwi gives in");
        Check(evening[1].portrait=="patjwi_angry" && evening[1].line.Contains("무슨 소리야") && evening[5].portrait=="patjwi_down","Patjwi has the face for each");
        stay.NextLine(); stay.NextLine(); stay.NextLine(); stay.NextLine(); Call(kong,"LateUpdate");
        Check(GameObject.Find("팥쥐").transform.position.x>WorldBuilder.Patjwi.x+.2f,"Patjwi shrinks back from the stare");
        Capture("stay-evening-stare",new Vector3(KongNightStay.RoomX,2,-10),KongNightStay.RoomSize);

        // The night runs by itself, picture after picture; then the morning.
        var view=Camera.main.GetComponent<View>();
        stay.Show(KongNightStay.Phase.Night,1); Call(view,"LateUpdate");
        float fit=Mathf.Max(KongNightStay.RoomSize,KongNightStay.PictureWidth/2/Camera.main.aspect);
        Check(stay.InRoom && Mathf.Abs(Camera.main.transform.position.x-KongNightStay.RoomX)<.01f && Mathf.Abs(Camera.main.orthographicSize-fit)<.01f,"The camera moves onto the pictures, one filling the screen: "+Camera.main.transform.position.x+" "+Camera.main.orthographicSize+" "+fit+" "+stay.InRoom);
        Capture("stay-night-house",new Vector3(KongNightStay.RoomX,2,-10),KongNightStay.RoomSize);
        stay.Show(KongNightStay.Phase.Night,KongNightStay.RoomAt+1);
        Check(stay.BedSprite=="lie" && !stay.ShadowShown,"He sleeps; nothing at the door yet");
        Capture("stay-night-sleep",new Vector3(KongNightStay.RoomX,2,-10),KongNightStay.RoomSize);
        stay.Show(KongNightStay.Phase.Night,KongNightStay.ShadowStop+.6f);
        Check(stay.ShadowShown && Mathf.Abs(stay.ShadowX)<.01f && stay.BedSprite=="lie","A shape stands square on the door");
        Capture("stay-night-shadow",new Vector3(KongNightStay.RoomX,2,-10),KongNightStay.RoomSize);
        stay.Show(KongNightStay.Phase.Night,KongNightStay.SitAt+1);
        Check(stay.BedSprite=="sit","He sits up");
        Capture("stay-night-sit",new Vector3(KongNightStay.RoomX,2,-10),KongNightStay.RoomSize);
        stay.Show(KongNightStay.Phase.Night,KongNightStay.EyeAt+.5f);
        Check(stay.HoleShown && stay.EyeShown,"The close shot: a hole in the paper, an eye at it");
        Capture("stay-night-eye",new Vector3(KongNightStay.RoomX,2,-10),KongNightStay.RoomSize);
        stay.Show(KongNightStay.Phase.Night,KongNightStay.LieAt+1);
        Check(stay.BedSprite=="lie" && !stay.ShadowShown && !stay.EyeShown,"It has gone; he lies down again");
        stay.Show(KongNightStay.Phase.Morning,1);
        Check(combat.Paused,"Morning comes");
        Capture("stay-morning-road",new Vector3(KongNightStay.RoomX,2,-10),KongNightStay.RoomSize);
        stay.Show(KongNightStay.Phase.Morning,KongNightStay.MorningRoomAt+1);
        Check(stay.BedSprite=="sit" && combat.Paused,"He is up, in the sun, the hole still in the door");
        Capture("stay-morning",new Vector3(KongNightStay.RoomX,2,-10),KongNightStay.RoomSize);
        // Her plea, his answer, the silence, the hill: he cannot leave without choosing.
        stay.Show(KongNightStay.Phase.Parting,0);
        Check(combat.Paused && !stay.Choosing && stay.PartingLines==KongNightStay.PartingAsk,"She asks him to stay on");
        stay.NextPart();
        Check(stay.Choosing,"He has to answer");
        stay.NextPart();
        Check(stay.Choosing && stay.PartingPage==KongNightStay.PartingAsk.Length-1,"There is no going on without an answer");
        foreach(var way in new[]{KongNightStay.PartingPolite,KongNightStay.PartingBlunt})
        {
            Check(System.Array.Exists(way,l=>l.line=="……"),"She falls silent");
            Check(System.Array.Exists(way,l=>l.line.Contains("뒷산")),"She asks him up to the hill");
            Check(way[0].portrait==null && way[way.Length-1].portrait==null,"He answers first and has the last thought");
            foreach(var l in way) if(l.portrait!=null && l.portrait!="stare") Check(JinaArt.Portrait(l.portrait)!=null,"Parting portrait "+l.portrait);
        }
        stay.Choose(true);
        Check(stay.Blunt && !stay.Choosing && stay.PartingLines==KongNightStay.PartingBlunt,"He says it to her face");
        stay.Wake(); Call(view,"LateUpdate");
        Check(kong.Blunt,"She remembers how he answered");
        Check(!stay.Playing && !stay.InRoom && kong.Stayed && combat.player.CanMove && Mathf.Abs(player.position.x-WorldBuilder.KongHouseX)<.01f && !combat.Paused,"He comes out of the house in control");
        Check(Mathf.Abs(Camera.main.transform.position.x-view.ViewX(player.position.x))<.01f && Mathf.Abs(Camera.main.orthographicSize-5.5f)<.01f,"The camera is back on the village");
        Check(GameObject.Find("잔치 명단")!=null,"Now a paper lies by the crocks");
        Capture("kong-morning",new Vector3(WorldBuilder.JangdokX-3,2,-10),5.5f);

        // Morning talk does not repeat the night; the three clues, then her mask drops because she is caught.
        kong.Open(W); Check(Field<string[]>(kong,"lines")[0].Contains("뒷산"),"Kongjwi speaks of the hill");
        for(int i=0,n=Field<string[]>(kong,"lines").Length;i<n;i++) kong.Next();
        Check(!stay.Playing && !kong.Revealed,"No second night");
        kong.Open(KongVillage.Who.Patjwi); Check(kong.Portrait=="patjwi" && JinaArt.Portrait("patjwi")!=null,"Patjwi speaks with her portrait");
        for(int i=0,n=Field<string[]>(kong,"lines").Length;i<n;i++) kong.Next();
        kong.ExamineCrocks(); kong.ReadFeastList();
        Check(kong.HeardPatjwi && kong.SawCrocks && kong.ReadList && kong.Clues==3,"Three clues");
        kong.Open(W);
        Check(System.Array.Exists(Field<string[]>(kong,"lines"),l=>l.Contains("들켰으니")) && System.Array.Exists(Field<string[]>(kong,"lines"),l=>l.Contains("젓갈로 담가")),"Caught, Kongjwi drops her mask");
        Check(kong.Portrait=="kongjwi" && Next(kong)=="kongjwi_true" && JinaArt.Portrait("kongjwi_true")!=null,"Her portrait turns after her first line");
        for(int i=0;i<2;i++) kong.Next();
        Check(kong.Revealed,"She is unmasked");
        Set(kong,"nextScene",0f); Call(kong);
        Check(kong.SceneAt<0,"No more scenes once she is unmasked");
        combat.Restart();
        Check(!kong.Revealed && !kong.Stayed && kong.Clues==0 && !kong.Met(W) && !kong.KeepsakeTold && !kong.IsOpen && !stay.Playing && GameObject.Find("잔치 명단")==null,"Restart forgets the clues and the night");
    }
    static string Next(KongVillage kong) { kong.Next(); return kong.Portrait; }

    // Words and small things added around the story; the sword's three steps; what the world stands on.
    static void Polish()
    {
        combat.Restart();
        var fresh=new QuestProgress();
        Check(ElderQuest.ElderPages(fresh).Length>=3 && string.Join("",ElderQuest.ElderPages(fresh)).Contains("달, 강, 산"),"The elder explains the way a page at a time, and gives the order of the signs");
        Check(EndingNarration.Coda(true,true,true)[0].Contains("은비녀") && EndingNarration.Coda(false,false,false)[0].Contains("잔치"),"The ending's last words follow what he saw in Kongbat");
        var W=KongVillage.Who.Patjwi;
        Check(string.Join("",KongVillage.Lines(W,true,true,true,true,false,true)).Contains("비녀"),"Once her sister is unmasked Patjwi points him to the hairpin");
        var kongjwiAfter=KongVillage.Lines(KongVillage.Who.Kongjwi,true,true,true,true,false,true);
        Check(kongjwiAfter.Length==2 && kongjwiAfter[1].Contains("뒷산"),"Unmasked, she only reminds him of the hill");
        Check(string.Join("",KongVillage.Lines(KongVillage.Who.Kongjwi,false,false,false,false,false,true,true))!=string.Join("",KongVillage.Lines(KongVillage.Who.Kongjwi,false,false,false,false,false,true,false)),"She speaks differently once he has said it to her face");
        Check(string.Join("",KongVillage.Lines(W,false,false,false,true,false,true)).Contains("배를 못 타"),"Patjwi tells him she cannot follow by boat");
        foreach(var who in new[]{KongVillage.Who.Anak,KongVillage.Who.Namu})
        {
            string before=string.Join("",KongVillage.Lines(who,false,false,false,false,false,false)), after=string.Join("",KongVillage.Lines(who,false,false,false,false,false,true)), last=string.Join("",KongVillage.Lines(who,true,true,true,true,false,true));
            Check(before!=after && after!=last,"The villagers' talk moves with the story");
        }
        foreach(var spot in RoadsideLore.Spots) Check(spot.x>-70 && spot.x<WorldBuilder.WorldEnd && !string.IsNullOrEmpty(spot.said) && !string.IsNullOrEmpty(spot.prompt),"Lore spot "+spot.prompt);
        var lore=combat.Lore; var p=combat.player.transform;
        p.position=new Vector3(RoadsideLore.Spots[0].x,p.position.y,0);
        Check(lore.Near()==0,"He can read what he stands by");
        p.position=new Vector3(WorldBuilder.Spawn.x,p.position.y,0);
        Check(SeonbiVisual.SwordLength(0)==SeonbiVisual.SwordDuration && SeonbiVisual.SwordHit(0)==SeonbiVisual.HitDelay,"The first cut is as it always was");
        Check(SeonbiVisual.SwordLength(1)<SeonbiVisual.SwordLength(0) && SeonbiVisual.SwordLength(2)>SeonbiVisual.SwordLength(0),"The second is quicker, the third heavier");
        for(int i=0;i<3;i++) Check(SeonbiVisual.SwordHit(i)<SeonbiVisual.SwordLength(i),"Each blow lands within its swing");
        foreach(var art in new[]{"stele","camp","village","forest","ferry","kong","pass"})
        {
            Check(GameObject.Find("지면 "+art)!=null && GameObject.Find("하늘 "+art)!=null,"Ground and sky for "+art);
            Check(JinaArt.Strip("ground_"+art)!=null,"Ground art for "+art);
        }
        foreach(var part in new[]{"arc_0","arc_2","spark_3","dust_3","ring_0","glint","seal"}) Check(JinaArt.Fx(part)!=null,"Effect "+part);
        foreach(var part in new[]{"grain_paper","grain_wood","grain_night","corner","vignette","icon_sword","icon_coin"}) Check(JinaUI.Art(part)!=null,"UI art "+part);
        foreach(var part in new[]{"ext_evening","ext_evening_flinch","ext_night","ext_night_dark","ext_morning","ext_rooster","room_night","room_night_front","room_night_floor","room_night_sit","room_morning","stare","close_paper","close_front","close_shadow","close_hole_2","close_eye_2","shadow_2"}) Check(JinaArt.Night(part)!=null,"Picture "+part);
        // Sparks and numbers leave no trace after a restart, and the clock is never left held.
        JinaFx.Hit(Vector3.zero,1,Color.white); JinaFx.Number(Vector3.zero,10,Color.white); JinaFx.Shock(Vector3.zero);
        combat.Restart();
        Check(Time.timeScale==1,"The clock runs at full speed after a restart");
    }
}
