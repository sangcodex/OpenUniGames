using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

// All three presets start facing north. Steering follows a deliberate orbit,
// but ignores the smaller automatic pan towards the path or an indoor exhibit.
// Damp the focus independently of zoom so a jump never pulls the whole terrain along.
internal sealed class ExploreCamera
{
    readonly Camera camera;
    readonly PaperBoom arm = new();
    readonly ExploreFocus focus;
    readonly ExploreSettings settings;
    readonly Campus campus;
    readonly CampusAtlas atlas = CampusAtlas.Current;
    Vector3 aim, velocity, ahead, lamp;
    float height, distance, yaw, azimuth, tilt, crossing, zoom = 1;
    float wantAzimuth, wantTilt, orbit, orbitGoal, boomAngle, homeFar, framing, span;
    bool flown;
    readonly float[] wheel = {1,1,1};

    internal Vector3 Direction(Vector3 arrow) => Quaternion.Euler(0, azimuth, 0) * arrow;

    internal float Bearing => azimuth;
    internal readonly MouseLook LookMode = new();

    internal void Look(Mouse mouse, int lens, bool riding)
    {
        if (mouse == null) return;
        if (LookMode.Enabled && !riding)
        {
            LookMode.Aim(mouse, ref azimuth, 0);
            wantAzimuth = azimuth;
            return;
        }
        var scroll = mouse.scroll.ReadValue().y;
        if (Abs(scroll) >= 100) scroll /= 120;
        if (Abs(scroll) > .001f)
            wheel[lens] = Clamp(wheel[lens] * Exp(-.099f * Clamp(scroll, -5, 5)), .714f, 1.39f);
        var drag = LookMode.Orbit(mouse, .228f, .151f);
        if (drag != Vector2.zero)
        {
            if (riding) orbitGoal += drag.x;
            else wantAzimuth = Repeat(wantAzimuth + drag.x + 180,360)-180;
            wantTilt = Clamp(wantTilt - drag.y, -14, 21);
        }
        if (mouse.middleButton.wasPressedThisFrame)
        {
            wantAzimuth = wantTilt = orbitGoal = 0;
            wheel[lens] = 1;
        }
    }

    internal ExploreCamera(ExploreSettings settings, Camera camera, Campus campus)
    {
        this.settings = settings;
        this.camera = camera;
        this.campus = campus;
        homeFar = camera.farClipPlane;
        focus = camera.gameObject.AddComponent<ExploreFocus>();
    }

    internal void Frame(Vector3 at, Vector3 light, Vector3 travelled, int lens, float dt, ExploreVoyage voyage, float jump, float fold, Vector3? landing)
    {
        bool wasFirst = LookMode.AtEye;
        LookMode.Frame(camera, !voyage.Riding, at + Vector3.up * jump, azimuth);
        if (wasFirst != LookMode.AtEye)
        {
            focus.enabled = !LookMode.AtEye;
            arm.Reset();
            velocity = Vector3.zero;
            dt = 1;
        }
        if (LookMode.AtEye)
        {
            flown = false;
            camera.farClipPlane = homeFar;
            orbitGoal = orbit = yaw = 0;
            campus.MakeWay(at, camera.transform.position, dt);
            RenderSettings.fogStartDistance = 8;
            RenderSettings.fogEndDistance = 48;
            return;
        }
        camera.orthographic=lens==1&&!voyage.Riding;
        var shot = settings.views[lens];
        float manual = 1 - Exp(-dt * 10.2f);
        zoom = Lerp(zoom, wheel[lens], manual);
        tilt = Lerp(tilt, wantTilt, manual);
        azimuth = LerpAngle(azimuth, wantAzimuth, manual);
        if (voyage.Riding)
        {
            Fly(voyage, lens, dt);
            return;
        }
        if (flown)
        {
            flown = false;
            camera.farClipPlane = homeFar;
            orbitGoal = orbit = 0;
            arm.Reset();
        }
        int id = atlas.Nearest(at);
        float room = atlas.site[id].RoomWeight(at);
        if (id == (int)CampusAtlas.Landmark.TeachingB)
            room = Max(room, campus.OpenClass);
        if (id == (int)CampusAtlas.Landmark.Innovation) room = Max(room, campus.Laboratory);
        if (id == (int)CampusAtlas.Landmark.FieldHouse) room = Max(room, campus.InArena);
        // Fly over the lintel, then release the pitch beyond the guard houses.
        // The arch and both glass booths remain three-dimensional on the reverse walk.
        var gate = atlas.site[(int)CampusAtlas.Landmark.FlightGate];
        var pass = gate.Local(at);
        float street = 1 - SmoothStep(0, 1, InverseLerp(6.7f, 11f, Abs(pass.x)));
        float through = street * (1 - SmoothStep(0, 1, InverseLerp(1.32f, 4.5f, Abs(pass.z - 1.6f))));
        crossing = Lerp(crossing, through, dt >= 1 ? 1 : 1 - Exp(-dt * 9.5f));
        if (id == (int)CampusAtlas.Landmark.FlightGate) room = 0;
        var hall=campus.RoomAt(at);
        if(hall!=null) room=Max(room,hall.info.OpenAmount(at));
        if (lens == 1) room *= hall==null?.48f:.8f;
        var close = settings.interior;
        float blend = dt >= 1 ? 1 : 1 - Exp(-dt / settings.lensTime);
        var motion = Vector3.ProjectOnPlane(travelled, Vector3.up);
        float roll = 1 - Exp(-dt / settings.lookTime);
        ahead = dt >= 1 ? Vector3.zero : Vector3.Lerp(ahead,
            Vector3.ClampMagnitude(motion / (dt * settings.walk), 1), roll);
        bool inspection = lens == 2;
        framing = Lerp(framing, fold, 1 - Exp(-dt * (fold > framing ? 10 : 4)));
        float extra = inspection ? framing : 0;
        float focusHeight = .72f + extra * .36f + Max(0, jump - .7f) * extra * .62f;
        float pull = Lerp(1, .29f, room) * Clamp01(shot.behind / settings.views[0].behind);
        // Frame the span between face and lantern without following the vertical
        // pendulum or the individual heel strikes.
        Vector3 bulb = Vector3.ClampMagnitude(Vector3.ProjectOnPlane(light - at, Vector3.up), 1.17f);
        lamp = dt >= 1 ? Vector3.zero : Vector3.Lerp(lamp, bulb, 1 - Exp(-dt * 4));
        Vector3 target = at + Vector3.up * focusHeight + lamp * Lerp(.185f, .077f, room) +
            (Direction(Vector3.forward) * settings.horizon + ahead * settings.lead) * pull * Min(1, zoom);
        float reachGoal = 0;
        if (landing.HasValue)
        {
            var lineToPad = landing.Value - at;
            target = at + lineToPad * .47f + Vector3.up * focusHeight;
            reachGoal = lineToPad.magnitude;
        }
        span = Lerp(span, reachGoal, 1 - Exp(-dt * (reachGoal > span ? 8 : 4)));
        if (dt >= 1) aim = target;
        else aim = Vector3.SmoothDamp(aim, target, ref velocity, settings.focusTime, Infinity, dt);

        // At lamp height, keep the line below the lintel of the library.
        // A close orbit should not jump to the roof when the door opens.
        float insideRange=inspection?Min(shot.behind,close.behind):close.behind;
        float insideLift=inspection?Min(shot.height,close.height):close.height;
        distance = Lerp(distance, Lerp(shot.behind, insideRange, room), blend);
        height = Lerp(height, Lerp(shot.height, insideLift, room), blend);
        yaw = LerpAngle(yaw, room * (inspection?-4f:-11f) + ahead.x * 3f, blend);
        camera.fieldOfView = Lerp(camera.fieldOfView, Lerp(shot.angle, inspection?shot.angle:close.angle, room), blend);
        float size = Lerp(zoom, 1 + (zoom - 1) * .63f, room);
        float range = Sqrt(height * height + distance * distance) * size;
        range = Max(range + extra * 1.33f, span * 2.2f);
        float pitchFloor = SmoothStep(0, 38, span / 5);
        float pitch = Clamp(Atan2(height, distance) * Rad2Deg + tilt + (size - 1) * 6, Max(inspection ? 4 : 23, pitchFloor), 70);
        // The two narrow slots are passable at eye level along the axis.
        // When looking across the wing let the camera clear the gate beam.
        float across = Abs(Sin(azimuth * Deg2Rad));
        float along = SmoothStep(0,1,InverseLerp(.18f,.68f,across));
        pitch = Lerp(pitch, Max(pitch, 65f), crossing * (inspection?along:1));
        Vector3 offset = Quaternion.Euler(pitch, yaw + azimuth, 0) * Vector3.back * range;
        // Resolve from the actual paper figure. A focus point ahead of the player
        // can lie beyond a wall. Never feed the shorter arm back into the zoom.
        Vector3 pivot = at + focusHeight * Vector3.up;
        Vector3 seat = aim + offset;
        Vector3 centre = aim;
        arm.Resolve(campus, ref seat, pivot, ref centre, dt, inspection);
        if(camera.orthographic)
        {
            float altitude=Max(7,range);
            centre = at + Vector3.ClampMagnitude(Vector3.ProjectOnPlane(aim - at, Vector3.up), span * .5f);
            seat = centre + Quaternion.Euler(79,azimuth,0) * Vector3.back * altitude;
            camera.orthographicSize = Max(Lerp(8.5f,3.6f,room) * zoom, .84f * span / Min(1, camera.aspect));
        }
        float reach = (seat - pivot).magnitude;
        centre = pivot + Vector3.ClampMagnitude(centre - pivot, reach * Lerp(.195f, .29f, Clamp01(span / 5)));
        Vector3 line = (centre - seat).normalized;
        camera.transform.SetPositionAndRotation(seat, Quaternion.LookRotation(line));
        pitch = Asin(Clamp(-line.y, -1, 1)) * Rad2Deg;
        campus.MakeWay(at,seat,dt);
        RenderSettings.fogStartDistance = reach + 4;
        RenderSettings.fogEndDistance = reach + 38;
        float eye = camera.WorldToScreenPoint(pivot).z;
        // A close view can start inside a folded crown. Keep the nearest part of
        // the frame clear while retaining the paving in the lower edge of the shot.
        float bottom = Sin(pitch * Deg2Rad) + Cos(pitch * Deg2Rad) *
                       Tan(camera.fieldOfView * Deg2Rad * .5f);
        float pavement = (camera.transform.position.y - at.y) / Max(.05f, bottom);
        float clear = Clamp(Min(eye - 2.38f, pavement * .78f), .09f, .42f);
        camera.nearClipPlane = SmoothStep(.09f, clear, InverseLerp(10.5f, 7.5f, eye));
        focus.SetPlane(eye, camera.orthographic?0:settings.aperture * (1 - .41f * room));
    }

    void Fly(ExploreVoyage ride, int lens, float dt)
    {
        bool first = !flown;
        if (first) { arm.Reset(); boomAngle = azimuth + yaw; }
        flown = true;
        camera.farClipPlane = ride.Plan.far;
        float t = dt >= 1 ? 1 : 1 - Exp(-dt * 6.8f);
        float attached = ride.Manifold;
        var shot = settings.views[lens];
        float speed = Clamp01(ride.Lean);
        float altitude = InverseLerp(0, ride.Plan.cruise, ride.Position.y);
        bool canopy = ride.Mode == ExploreRide.Canopy;
        float radius = ride.Plan.zoom[(int)ride.Mode] * (lens == 1 ? 1.85f : lens == 2 ? .69f : 1);
        if (ride.Showing && !canopy) radius *= Lerp(.76f, 1, ride.Progress);
        radius *= 1 + speed * .12f;
        float pitch = (canopy ? 19 : 21) + altitude * (canopy ? 9 : 15) + (lens == 1 ? 12 : 0);
        float cross = ride.Showing ? Lerp(66, 23, SmoothStep(0, 1, InverseLerp(.35f, 1, ride.Progress))) : 23;
        if (canopy) cross = 29;
        if (ride.Mode == ExploreRide.Skiff) { pitch = 33; cross = 49; }
        orbit = LerpAngle(orbit, orbitGoal, t);
        float face = LerpAngle(azimuth, ride.Heading - cross + orbit, attached);
        boomAngle = LerpAngle(boomAngle, face, t);
        distance = Lerp(distance, Lerp(shot.behind, Cos(pitch * Deg2Rad) * radius, attached), t);
        height = Lerp(height, Lerp(shot.height, Sin(pitch * Deg2Rad) * radius, attached), t);
        yaw = DeltaAngle(azimuth, boomAngle);
        float orbitPitch = Clamp(Atan2(height, distance) * Rad2Deg + tilt, 8, 70);
        float armLength = Sqrt(height * height + distance * distance) * zoom;
        float centreHeight = Lerp(.72f, canopy ? .91f : .35f, ride.Mounted);
        Vector3 pivot = ride.Position + Vector3.up * centreHeight;
        Vector3 direction = Quaternion.Euler(0, boomAngle, 0) * Vector3.forward;
        // Never damp the carrier's altitude: a rising accordion would leave the frame.
        Vector3 lead = direction * ((.31f + speed * .39f) * attached);
        aim = pivot + lead;
        ahead = velocity = Vector3.zero;
        var centre = aim;
        var seat = aim + Quaternion.Euler(orbitPitch, boomAngle, 0) * Vector3.back * armLength;
        arm.Resolve(campus, ref seat, pivot, ref centre, dt);
        var axis = (centre - seat).normalized;
        camera.fieldOfView = Lerp(camera.fieldOfView,
            Lerp(shot.angle, (canopy ? 49f : 42f) + speed * 3 + (lens == 1 ? 9 : 0), attached), t);
        camera.transform.SetPositionAndRotation(seat, Quaternion.LookRotation(axis));
        camera.nearClipPlane = .08f;
        campus.MakeWay(ride.Position,seat,dt);
        float depth = Vector3.Dot(pivot - seat, axis);
        focus.SetPlane(depth, Lerp(settings.aperture, ride.Plan.aperture, attached));
    }

    internal void Atmosphere(ExploreVoyage ride)
    {
        if (!ride.Airborne) return;
        float sky = SmoothStep(0, 1, InverseLerp(0,ride.Plan.cruise,ride.Position.y));
        RenderSettings.fogStartDistance += sky * ride.Plan.height;
        RenderSettings.fogEndDistance += sky * (ride.Plan.far * .66f);
    }
}
