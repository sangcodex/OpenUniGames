using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static Paper;

internal sealed class CampusCamera : System.IDisposable
{
    readonly Camera eye;
    readonly Light sun;
    readonly CampusWalk spec;
    readonly CampusSheet sheet;
    readonly CampusArchive.Page page;
    readonly Material sky;
    float orbit, pitchOffset, yaw, pitch, arm, reach, shoulder;
    bool ridden;
    Vector3 chest, previousPivot, previousBack;
    internal float Bearing => page.bearing;
    internal readonly MouseLook LookMode = new();

    internal CampusCamera(Camera eye, Light sun, CampusWalk spec, CampusSheet sheet, CampusArchive.Page page)
    {
        this.eye=eye;
        this.sun=sun;
        this.spec=spec;
        this.sheet=sheet;
        this.page=page;
        yaw=page.bearing;
        eye.nearClipPlane=.051f;
        eye.farClipPlane=spec.sky;
        ConfigureCamera(eye,45,.32f);
        eye.clearFlags=CameraClearFlags.Skybox;
        sky=new Material(Resources.Load<Shader>("Sky")) {
            mainTexture=Resources.Load<Material>("Stocks/Stationery").mainTexture
        };
        RenderSettings.skybox=sky;
        RenderSettings.fog=false;
        RenderSettings.sun=sun;
        sun.shadowBias=.026f;
        sun.shadowNormalBias=.18f;
        sun.shadowNearPlane=.19f;
        Shader.SetGlobalFloat("_Morning",1);
        Shader.SetGlobalFloat("_Reading",0);
        Shader.SetGlobalFloat("_Sunset",0);
        Shader.SetGlobalVector("_WalkWeather",new Vector4(0,0,0,1));
        Shader.SetGlobalVector("_WalkSeason",new Vector4(1,0,0,0));
        Shader.SetGlobalVector("_WalkMist",Vector4.zero);
        Day();
    }

    // Ground movement uses PaperVolume. A sight line can pass above the
    // walls and still hit an eave, a sloping roof or a pavilion lintel.
    // Share the real triangles on a child excluded from ordinary raycasts.
    // Only the view sweep below opts in to this layer.
    internal static void BindPaper(PaperModel halls, PaperModel gardens)
    {
        void Register(Transform part)
        {
            if (!part.TryGetComponent<MeshFilter>(out var filter) || !filter.sharedMesh) return;
            var surface=new GameObject(part.name+" sight") { layer=2 };
            surface.transform.SetParent(part,false);
            var shell=surface.AddComponent<MeshCollider>();
            shell.sharedMesh=filter.sharedMesh;
        }
        foreach (var part in halls.Parts) Register(part);
        foreach (var part in gardens.Parts)
        {
            var name=part.name;
            // A trunk volume ends at the fork. During a descent the boom
            // crosses the folded crown well above it. Use each tree's actual
            // pruned mesh and transform, without widening its walking volume.
            if (name is "Overpass" or "CloudRoof" or "ChulanReading" or "Ridge" or "Grandstand" or
                "RainGallery" or "PaperBusStop" or "LibrarySteps" or "PaperLanding" or
                "RoundCourt" or "TeachingStairs" or "StairGardens" or "SouthCycleShed" or
                "LaundryRacks" or "RoadMedian" ||
                name.StartsWith("Street_",System.StringComparison.Ordinal) ||
                name.StartsWith("Fit_Street_",System.StringComparison.Ordinal) ||
                name.StartsWith("Avenue_",System.StringComparison.Ordinal) ||
                name.StartsWith("Wenya",System.StringComparison.Ordinal) ||
                name.StartsWith("Crown_",System.StringComparison.Ordinal) ||
                name.StartsWith("Palm_",System.StringComparison.Ordinal) ||
                name.StartsWith("Shore_",System.StringComparison.Ordinal) ||
                name.StartsWith("FlowerBox_",System.StringComparison.Ordinal) ||
                name.StartsWith("Read_",System.StringComparison.Ordinal) ||
                name.StartsWith("StreamBridge_",System.StringComparison.Ordinal) ||
                name.StartsWith("Stone_",System.StringComparison.Ordinal) ||
                name.StartsWith("Inscription_",System.StringComparison.Ordinal) ||
                name.StartsWith("Trellis_",System.StringComparison.Ordinal) ||
                name.StartsWith("Post_",System.StringComparison.Ordinal))
                Register(part);
        }
        Physics.SyncTransforms();
    }

    internal void Day()
    {
        bool dark=page.Theme.IsNight();
        var a=spec.sun;
        sun.transform.rotation=Quaternion.Euler(a[0],a[1],a[2]);
        sun.color=Dye(dark?"96b6eb":"ffebc8");
        sun.intensity=dark?.68f:1.15f;
        sun.shadowStrength=dark?.63f:.84f;
        ExploreSky.Apply(page.Theme,sky,sun,sheet.entry[2],0,
            Dye(dark?"152f59":sheet.Old?"8bcad6":"72bfde"),
            Dye(dark?"6881ae":sheet.Old?"ffdeb4":"fce9ce"),1.15f);
    }

    internal bool Look(Mouse mouse, bool riding)
    {
        if (mouse==null) return false;
        if (LookMode.Enabled && !riding) return LookMode.Aim(mouse,ref page.bearing,sheet.entry[2]);
        float wheel=mouse.scroll.ReadValue().y;
        if (Abs(wheel)>100) wheel/=120;
        if (wheel!=0) page.zoom=Clamp(page.zoom*Exp(-.098f*Clamp(wheel,-5,5)),.72f,1.36f);
        if (mouse.middleButton.wasPressedThisFrame)
        {
            page.bearing=sheet.entry[2];
            page.zoom=1;
            orbit=pitchOffset=0;
            return true;
        }
        var d=LookMode.Orbit(mouse,.225f,.156f);
        if (d==Vector2.zero) return wheel!=0;
        if (riding) orbit+=d.x;
        else page.bearing=Repeat(page.bearing+d.x,360);
        pitchOffset=Clamp(pitchOffset-d.y,-28,33);
        return true;
    }

    internal Vector3 Direction(Vector3 d) => Quaternion.Euler(0,page.bearing,0)*d;

    // Every proposed sight line has to clear the same solid volumes as the walker.
    float Length(Vector3 pivot, Vector3 back, float wanted, float ceiling)
    {
        if (back.y>.001f) wanted=Min(wanted,(ceiling-pivot.y)/back.y);
        if (sheet.DeckHit(new Ray(pivot,back),spec.front,out var deck) && deck<wanted)
            wanted=Max(.11f,deck-.044f);
        if (Physics.SphereCast(pivot,spec.front,back,out var hit,wanted,~0,QueryTriggerInteraction.Ignore))
            wanted=Max(.11f,hit.distance-.071f);
        // A view aimed above the hood can clear a low rail while the
        // actual line from the chest is still blocked.
        var sight=pivot+back*wanted-chest;
        float span=sight.magnitude;
        if (span>.001f && sheet.DeckHit(new Ray(chest,sight/span),spec.front*.57f,out deck) && deck<span)
            wanted=Min(wanted,Max(.11f,wanted*deck/span-.046f));
        if (span>.001f && Physics.SphereCast(chest,spec.front,sight/span,out hit,span,~0,QueryTriggerInteraction.Ignore))
            wanted=Min(wanted,Max(.11f,wanted*hit.distance/span-.046f));
        return wanted;
    }

    // In the narrow lanes behind the old dormitories the stand-off can be
    // smaller than the height of the keeper. Look along the lane from one
    // shoulder. Keep that side until the original line of sight clears.
    Vector3 Follow(Vector3 pivot, float ceiling, float t, out float length)
    {
        Vector3 Back(float side, float angle) => Quaternion.Euler(angle,yaw+side,0)*Vector3.back;
        var straight=Back(0,pitch);
        float clear=Length(pivot,straight,reach,ceiling);
        float wanted=0;
        float angle=pitch;
        if (clear<2.35f)
        {
            float best=clear;
            float first=shoulder<0?-1:1;
            for (int i=0; i<5; i++)
            for (int j=0; j<(i==0?1:2); j++)
            {
                float side=(j==0?first:-first)*i*22.5f;
                float tilt=Clamp(pitch,7,26);
                float distance=Length(pivot,Back(side,tilt),Min(reach,2.87f),ceiling);
                float score=distance-Abs(side)*.006f-Abs(shoulder-side)*.003f;
                if (score<=best+.06f) continue;
                wanted=side;
                angle=tilt;
                best=score;
            }
        }
        float blend=Lerp(shoulder,wanted,t);
        var back=Back(blend,angle);
        length=Length(pivot,back,reach,ceiling);
        // A sudden obstruction can interrupt the interpolated path. Try
        // the full lateral swing and a raised line before moving in closer.
        if (length<1.86f)
        {
            float best=length;
            for (int i=0;i<4;i++)
            {
                float tilt=Lerp(angle,61,i/3f);
                var d=Back(wanted,tilt);
                float n=Length(pivot,d,Min(reach,2.87f),ceiling);
                if (n<=best+.08f) continue;
                length=best=n;
                back=d;
                blend=wanted;
                if (n>2.13f) break;
            }
        }
        shoulder=blend;
        return back;
    }

    // The outer edge of a paper canopy can enter the line of sight in
    // one frame. Sample the next stretch of flight so the camera eases
    // in before it reaches the edge. Never extend beyond the current hit.
    float Anticipate(Vector3 pivot, Vector3 back, float limit, float dt)
    {
        var travel=pivot-previousPivot;
        var turn=back-previousBack;
        float motion=travel.magnitude+4*turn.magnitude;
        if (motion<.4f*dt || limit<2.8f) return limit;
        float stride=Min(.04f/dt,.68f/motion);
        for (int i=1; i<=12; i++)
        {
            float n=stride*i;
            var ahead=pivot+n*travel;
            var angle=(back+n*turn).normalized;
            if (Physics.SphereCast(ahead,spec.front+.12f,angle,out var hit,limit,~0,QueryTriggerInteraction.Ignore))
                limit=Min(limit,Max(2.8f,hit.distance-.13f)+i*.41f);
        }
        return limit;
    }

    // Look back through the actual near plane. A leaf can show its
    // reverse to the outward sweep, and the uphill floor may have lifted
    // the seat into a trunk after the straight sweep cleared its base.
    Vector3 Seat(Vector3 pivot, Vector3 back, float length)
    {
        var seat=pivot+back*length;
        seat.y=Max(seat.y,sheet.Elevation(seat)+.26f);
        return seat;
    }

    Vector3 ClearSeat(Vector3 pivot, Vector3 back)
    {
        var seat=Seat(pivot,back,arm);
        for (int i=0;i<8 && arm>.19f;i++)
        {
            var line=chest-seat;
            float span=line.magnitude;
            if (Physics.CheckSphere(seat,.09f,~0,QueryTriggerInteraction.Ignore))
                arm=Max(.11f,arm-.22f);
            else if (span>.01f && Physics.SphereCast(seat,.085f,line/span,out var hit,span,~0,QueryTriggerInteraction.Ignore))
                arm=Max(.11f,arm*(1-hit.distance/span)-.23f);
            else break;
            seat=Seat(pivot,back,arm);
        }
        return seat;
    }

    internal void Frame(Vector3 p, float jump, CampusSheet.Site room, CampusSheet.Site nearby, ExploreVoyage ride, float dt)
    {
        eye.orthographic=page.lens==2 && !ride.Riding && room==null;
        float t=dt>=1?1:1-Exp(-dt*9);
        float[] lens=room!=null ? spec.inside : page.lens==1 ? spec.near : page.lens==2 ? spec.far : spec.normal;
        float altitude=room!=null ? 1.03f : page.lens==0 ? 1.41f : .96f;
        float desiredPitch=Atan2(lens[1]-altitude,lens[2])*Rad2Deg;
        float desiredReach=Sqrt(Pow(lens[1]-altitude,2)+Pow(lens[2],2));
        if(page.lens==1&&room==null&&!ride.Riding){desiredPitch=42;desiredReach=12;}
        float desiredYaw=page.bearing;
        float fov=lens[0];
        if (ride.Riding)
        {
            float weight=ride.Manifold;
            float spread=ride.Showing?Lerp(58,19,ride.Progress):19;
            float range=ride.Plan.zoom[(int)ride.Mode];
            bool chute=ride.Mode==ExploreRide.Canopy;
            desiredReach=Lerp(desiredReach,range*(page.lens==2?1.72f:page.lens==1?.74f:1),weight);
            desiredYaw=LerpAngle(page.bearing,ride.Heading-spread+orbit,weight);
            desiredPitch=Lerp(desiredPitch,ride.Airborne?19+Clamp01(p.y/ride.Plan.cruise)*19:29,weight);
            fov=Lerp(fov,chute?50:43,weight);
            altitude=Lerp(altitude,chute?.92f:.34f,ride.Mounted);
        }
        else if (ridden)
        {
            page.bearing=desiredYaw=ride.Heading;
            orbit=0;
        }
        ridden=ride.Riding;
        if (LookMode.AtEye) { t=1; shoulder=0; }
        LookMode.Frame(eye,!ride.Riding,p+Vector3.up*jump,page.bearing);
        Shader.SetGlobalVector("_WalkOrigin",new Vector4(p.x,ride.Riding?.065f:p.y+.044f,p.z,0));
        if (LookMode.AtEye) return;
        yaw=LerpAngle(yaw,desiredYaw,t);
        reach=Lerp(reach,desiredReach*page.zoom,t);
        float ceiling=room==null ? spec.sky : room.house?.Ceiling(p) ?? room.plinth+(room.room=="basket"?5.75f:3.32f);
        // The ceiling rises with the stairwell. The sight sweep also tests
        // the real soffit, including the atrium and the open sports gallery.
        if (room?.directory!=null) ceiling=Min(room.plinth+room.directory.ceiling-.23f,p.y+2.72f);
        var pivot=p+Vector3.up*(altitude+jump*.71f);
        chest=p+Vector3.up*(jump+ride.Size*.59f);
        float attention=0;
        if (!ride.Riding && room==null && page.lens==0 && nearby.Open && nearby.signTop.y>0)
        {
            float off=Abs(DeltaAngle(yaw,nearby.angle));
            attention=SmoothStep(0,1,InverseLerp(5,1,(p-nearby.Door).magnitude))*
                InverseLerp(32,8,off)*InverseLerp(9,1,Abs(pitchOffset))*
                InverseLerp(.21f,.025f,Abs(page.zoom-1));
            if (attention>0)
            {
                // The reading room faces a low sloping bridge. Look over
                // its rail when possible, leaving both feet on the lane.
                for (float tilt=desiredPitch;tilt<=39;tilt+=6)
                {
                    var vector=Quaternion.Euler(tilt,yaw,0)*Vector3.back;
                    if (Length(pivot,vector,reach,ceiling)<reach-.02f) continue;
                    desiredPitch=Lerp(desiredPitch,tilt,attention);
                    break;
                }
            }
        }
        pitch=Lerp(pitch,Clamp(desiredPitch+pitchOffset,-6,73),t);
        var back=Follow(pivot,ceiling,t,out float limit);
        var target=ride.Airborne && dt>0 && dt<.2f ? Anticipate(pivot,back,limit,dt) : limit;
        previousPivot=pivot;
        previousBack=back;
        float next=Lerp(arm,target,t);
        if (ride.Airborne && dt<.2f)
            next=target<arm ? MoveTowards(arm,target,dt*20) : Min(next,arm+dt*13);
        arm=Min(limit,next);
        var seat=ClearSeat(pivot,back);
        float lead=room!=null?.22f:ride.Riding?.27f:.51f;
        var aim=pivot-Vector3.ProjectOnPlane(back,Vector3.up)*(lead*Clamp01(arm/3));
        var direction=Quaternion.LookRotation(aim-seat);
        attention*=InverseLerp(2.35f,4.8f,arm)*InverseLerp(30,5,Abs(shoulder));
        if (attention>0)
        {
            // Fit the inscription between the two rows of controls.
            float span=Vector3.Angle(nearby.signTop-seat,p-seat);
            float lensAngle=2*Atan(Tan(Min(62,span)*.5f*Deg2Rad)/.641f)*Rad2Deg;
            fov=Lerp(fov,Clamp(lensAngle,fov,69),attention);
        }
        eye.fieldOfView=Lerp(eye.fieldOfView,Lerp(68,fov,InverseLerp(1.55f,2.75f,arm)),t);
        if (!ride.Riding)
            direction=KeepInFrame(direction,seat,p+Vector3.up*jump,nearby.signTop,attention);
        if(eye.orthographic)
        {
            eye.orthographicSize=8.5f*page.zoom;
            direction=Quaternion.Euler(79,yaw,0);
            seat=p+direction*Vector3.back*desiredReach;
        }
        eye.transform.SetPositionAndRotation(seat,direction);
    }

    // A column behind the keeper can shorten the arm to a fraction of its
    // usual length. Pivot in place so the boots clear the caption and the face
    // stays above the stamp button. The camera never backs through the column.
    Quaternion KeepInFrame(Quaternion direction, Vector3 seat, Vector3 boots, Vector3 sign, float attention)
    {
        var local=Quaternion.Inverse(direction);
        float Down(Vector3 p)
        {
            var v=local*(p-seat);
            return Atan2(-v.y,v.z)*Rad2Deg;
        }
        float k=Tan(.5f*eye.fieldOfView*Deg2Rad);
        float body=Down(chest);
        float feet=Down(boots);
        float raise=Max(body-Atan(.29f*k)*Rad2Deg,feet-Atan(.57f*k)*Rad2Deg);
        float tilt=Clamp(raise,0,Max(0,body));
        if (attention>0)
        {
            float lower=Max(body-Atan(.395f*k)*Rad2Deg,feet-Atan(.695f*k)*Rad2Deg);
            float upper=Down(sign)+Atan(.642f*k)*Rad2Deg;
            tilt=Lerp(tilt,Max(lower,Min(tilt,upper)),attention);
        }
        return direction*Quaternion.Euler(tilt,0,0);
    }

    internal void LightWalker(ExploreWalker walker)
    {
        if (LookMode.AtEye) { MouseLook.ClearHighlights(); return; }
        var q=eye.WorldToScreenPoint(walker.BodyPosition);
        var lamp=eye.WorldToScreenPoint(walker.LampPosition);
        // These two scenes draw directly to the display. SV_Position on
        // Metal starts at the top, whereas WorldToScreenPoint starts below.
        if (SystemInfo.graphicsUVStartsAtTop && !eye.targetTexture)
        {
            q.y=eye.pixelHeight-q.y;
            lamp.y=eye.pixelHeight-lamp.y;
        }
        float size=eye.orthographic?walker.Scale*eye.pixelHeight/(2*eye.orthographicSize):walker.Scale*eye.pixelHeight/(2*Max(1,q.z)*Tan(eye.fieldOfView*Deg2Rad*.5f));
        float close=1-SmoothStep(0,1,InverseLerp(2.3f,5,q.z));
        float bias=Lerp(.42f,.18f,close);
        Shader.SetGlobalVector("_Reader",new Vector4(q.x,q.y,q.z+bias,size*Lerp(.69f,.52f,close)));
        Shader.SetGlobalVector("_Friend",new Vector4(lamp.x,lamp.y,lamp.z+bias,size*.35f));
    }

    public void Dispose()
    {
        Shader.SetGlobalVector("_Reader",Vector4.zero);
        Shader.SetGlobalVector("_Friend",Vector4.zero);
        Shader.SetGlobalVector("_WalkWeather",Vector4.zero);
        Shader.SetGlobalVector("_WalkSeason",Vector4.zero);
        Shader.SetGlobalVector("_WalkOrigin",Vector4.zero);
        Shader.SetGlobalFloat("_Evening",0);
        Object.Destroy(sky);
    }
}
