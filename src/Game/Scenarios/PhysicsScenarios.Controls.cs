using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace TrashTruck.Game;

/// <summary>
/// Scenarios of the player's controls and camera, fed with real input events. Input is global, so only one truck
/// may listen at a time: their windows must not overlap.
/// </summary>
public partial class PhysicsScenarios
{
    private const float ControlsFrom = 45;
    private const float ControlsTo = 64;
    /// <summary>Clearly above what the brakes reach with the key at full pressure the moment it is touched.</summary>
    private const float TappedBrakeHotC = 170;
    private const float CameraEndsAt = 22;
    private const float OrbitFrom = 23;
    private const float OrbitDrivesAt = 34;

    private static DrivingSettings Driving => GD.Load<DrivingSettings>("res://Driving/DrivingSettings.tres");

    private readonly List<(float Time, float Behind, float WallGap)> _cameraSamples = [];
    /// <summary>Angle around the truck in degrees: 0 behind it, 90 on its right side, 180 in front.</summary>
    private readonly List<(float Time, float Angle, float Height, float WallGap)> _orbitSamples = [];
    private float _rampCameraClosest = float.MaxValue;

    private void LaunchControls()
    {
        Launch("Teclado: descida longa em 4ª", HillTop, DescendByKeyboard(new(Driving)), full: true, endsAt: LongDescentEndsAt);
        Launch("Teclado e controle", Pad("AsphaltPad"), Replay(new(Driving), ControlsScript(), until: ControlsTo), endsAt: ControlsTo + 1);

        // Backed up close to the wall past the end of the straight, then driven away from it.
        var wall = GetNode<Node3D>("TestTrack/Wall");
        var camera = AddChaseCamera();
        Launch("Câmera externa", StraightStart, FilmedBy(camera, d =>
        {
            _cameraSamples.Add((d.Time, DistanceBehind(camera, d.Truck), wall.GlobalPosition.Z - camera.Camera.GlobalPosition.Z));
            return d.Time < SettledAt || d.Truck.GlobalPosition.Z < 5 ? new(Brake: 1) : new(d.ThrottleFor(4));
        }), endsAt: CameraEndsAt);

        // Backed up to the wall, looked at from all around, then driven away.
        var orbitCamera = AddChaseCamera();
        var look = Replay(new(Driving), OrbitScript(), until: OrbitDrivesAt);
        Launch("Câmera ao redor", StraightStart, FilmedBy(orbitCamera, d =>
        {
            look(d);
            var offset = d.Truck.ToLocal(orbitCamera.Camera.GlobalPosition);
            _orbitSamples.Add((d.Time, Mathf.RadToDeg(Mathf.Atan2(offset.X, offset.Z)), offset.Y, wall.GlobalPosition.Z - orbitCamera.Camera.GlobalPosition.Z));
            return d.Time < OrbitDrivesAt ? new(Brake: 1) : new(d.ThrottleFor(4));
        }), endsAt: OrbitDrivesAt + 7);

        // Nose down on the ramp the back of the roof rises into the arm, which has to leave its own truck out.
        var rampCamera = AddChaseCamera();
        Launch("Câmera na rampa", Spot("Ramp").RotatedLocal(Vector3.Up, Mathf.Pi), FilmedBy(rampCamera, d =>
        {
            if (d.Time > SettledAt) _rampCameraClosest = Math.Min(_rampCameraClosest, DistanceBehind(rampCamera, d.Truck));
            return new(Brake: 1);
        }), endsAt: SettledAt + 2);
        // Solid for this camera only, so that the other trucks do not run into it.
        const uint CameraTruckLayer = 2;
        Drive("Câmera na rampa").Truck.CollisionLayer = CameraTruckLayer;
        rampCamera.GetNode<SpringArm3D>("Arm").CollisionMask |= CameraTruckLayer;
    }

    private ChaseCamera AddChaseCamera()
    {
        var camera = GD.Load<PackedScene>("res://Driving/ChaseCamera.tscn").Instantiate<ChaseCamera>();
        AddChild(camera);
        return camera;
    }

    /// <summary>The camera starts following on the first tick, once, as when the game drops the truck.</summary>
    private static Func<TestDrive, TruckCommands> FilmedBy(ChaseCamera camera, Func<TestDrive, TruckCommands> driver)
    {
        var isFollowing = false;
        return drive =>
        {
            if (!isFollowing) camera.Follow(drive.Truck);
            isFollowing = true;
            return driver(drive);
        };
    }

    private static float DistanceBehind(ChaseCamera camera, Truck truck) =>
        Recording.Flat(camera.Camera.GlobalPosition - truck.GlobalPosition).Length();

    /// <summary>Holds the speed down a slope with taps on the brake key, in 4th gear chosen by the keys.</summary>
    private static Func<TestDrive, TruckCommands> DescendByKeyboard(PlayerControls controls)
    {
        var keys = new List<(float At, InputEvent Event)>(
            [.. Tap(0.2f, Key.M), .. Tap(0.5f, Key.E), .. Tap(0.8f, Key.E), .. Tap(1.1f, Key.E)]);
        keys.Add((0, KeyEvent(Key.S, true)));
        var replay = Replay(controls, keys, until: LongDescentEndsAt);
        var braking = true;
        return drive =>
        {
            if (drive.Time >= SettledAt)
            {
                var wants = drive.Truck.ForwardSpeed > DescentSpeed + (braking ? -0.3f : 0.3f);
                if (wants != braking) Send(KeyEvent(Key.S, braking = wants));
            }

            if (drive.Time >= LongDescentEndsAt - 0.1f && braking) Send(KeyEvent(Key.S, braking = false));
            return replay(drive);
        };
    }

    private static List<(float At, InputEvent Event)> ControlsScript() =>
    [
        // Keyboard: ramps.
        (ControlsFrom, KeyEvent(Key.D, true)), (ControlsFrom, KeyEvent(Key.W, true)),
        (47, KeyEvent(Key.D, false)), (47, KeyEvent(Key.W, false)),
        // Controller: gradual and direct.
        (48, Axis(JoyAxis.TriggerRight, 0.5f)), (48, Axis(JoyAxis.LeftX, 0.5f)),
        (50, Axis(JoyAxis.TriggerRight, 1)),
        (51, Axis(JoyAxis.TriggerRight, 0)), (51, Axis(JoyAxis.LeftX, 0)),
        // Back to the keyboard.
        (52, KeyEvent(Key.W, true)), (53, KeyEvent(Key.W, false)),
        (53.5f, Axis(JoyAxis.TriggerLeft, 0.5f)), (54.5f, Axis(JoyAxis.TriggerLeft, 0)),
        (55, KeyEvent(Key.S, true)), (56.5f, KeyEvent(Key.S, false)),
        (57, KeyEvent(Key.Left, true)), (58, KeyEvent(Key.Left, false)),
        (58, Axis(JoyAxis.LeftX, -1)), (59, Axis(JoyAxis.LeftX, 0)),
        // Both at once, with the brake held to have the truck stopped for the gearbox.
        (59, Axis(JoyAxis.TriggerRight, 0.5f)), (59, KeyEvent(Key.W, true)),
        (60, Axis(JoyAxis.TriggerRight, 0)), (60, KeyEvent(Key.W, false)),
        (59.5f, KeyEvent(Key.S, true)), (ControlsTo, KeyEvent(Key.S, false)),
        .. Tap(60.2f, Key.R), .. Tap(60.7f, JoyButton.B),
        .. Tap(61.2f, Key.M), .. Tap(61.6f, JoyButton.RightShoulder), .. Tap(62, Key.E),
        .. Tap(62.4f, JoyButton.LeftShoulder), .. Tap(62.8f, Key.Q), .. Tap(63.2f, JoyButton.X),
    ];

    /// <summary>Sends each event when its time comes and lets the player's controls read them, from the first event on.</summary>
    private static Func<TestDrive, TruckCommands> Replay(PlayerControls controls, List<(float At, InputEvent Event)> script, float until)
    {
        var pending = new Queue<(float At, InputEvent Event)>(script.OrderBy(step => step.At));
        var from = pending.Peek().At;
        return drive =>
        {
            // Another truck may be listening outside this window.
            if (drive.Time < from) return new(Brake: 1);
            while (pending.TryPeek(out var step) && drive.Time >= step.At) Send(pending.Dequeue().Event);
            return drive.Time <= until ? controls.Next(drive.Truck, 1f / Engine.PhysicsTicksPerSecond) : new(Brake: 1);
        };
    }

    private static List<(float At, InputEvent Event)> OrbitScript() =>
    [
        // A drag to the left takes the camera to the right side. Without the button the mouse does nothing.
        .. Enumerable.Range(0, 30).Select(i => (OrbitFrom + i / 60f, (InputEvent)Drag(new(-10, 0), MouseButtonMask.Right))),
        .. Enumerable.Range(0, 30).Select(i => (OrbitFrom + 2 + i / 60f, (InputEvent)Drag(new(-10, 0), 0))),
        .. Enumerable.Range(0, 60).Select(i => (OrbitFrom + 3 + i / 60f, (InputEvent)Drag(new(0, 40), MouseButtonMask.Right))),
        // Down again, to where the wall is in the way, and more than one full turn on the stick.
        .. Enumerable.Range(0, 20).Select(i => (OrbitFrom + 4.6f + i / 60f, (InputEvent)Drag(new(0, -40), MouseButtonMask.Right))),
        (OrbitFrom + 5, Axis(JoyAxis.RightX, 1)), (OrbitFrom + 9, Axis(JoyAxis.RightX, 0)),
    ];

    private static InputEventMouseMotion Drag(Vector2 relative, MouseButtonMask buttons) => new() { Relative = relative, ButtonMask = buttons };

    private static void Send(InputEvent @event)
    {
        Input.ParseInputEvent(@event);
        Input.FlushBufferedEvents();
    }

    private static InputEventKey KeyEvent(Key key, bool pressed) => new() { PhysicalKeycode = key, Keycode = key, Pressed = pressed };

    private static InputEventJoypadMotion Axis(JoyAxis axis, float value) => new() { Axis = axis, AxisValue = value };

    private static InputEventJoypadButton ButtonEvent(JoyButton button, bool pressed) => new() { ButtonIndex = button, Pressed = pressed };

    private static IEnumerable<(float At, InputEvent Event)> Tap(float at, Key key) =>
        [(at, KeyEvent(key, true)), (at + 0.1f, KeyEvent(key, false))];

    private static IEnumerable<(float At, InputEvent Event)> Tap(float at, JoyButton button) =>
    [
        (at, ButtonEvent(button, true)),
        (at + 0.1f, ButtonEvent(button, false)),
    ];

    private void CheckControls()
    {
        var descent = Drive("Teclado: descida longa em 4ª");
        var tapping = descent.Between(SettledAt, LongDescentEndsAt);
        Check("Teclado, descida: pedal chega ao fundo", descent.Between(0, SettledAt).Last.Commands.Brake, b => b == 1, "de freio");
        Check("Teclado, descida: segura a 4ª", tapping.Samples.Count(s => s.Gear != 4), count => count == 0, "quadros fora");
        Check("Teclado, descida: velocidade mantida", descent.Between(20, LongDescentEndsAt).Samples.Average(s => s.ForwardSpeed), s => Math.Abs(s - DescentSpeed) < 1, "m/s");
        Check("Teclado, descida: toques no freio aquecem", tapping.HottestBrakeC, c => c > TappedBrakeHotC, "°C");
        var radius = descent.Truck.Spec.WheelRadius;
        Check("Teclado, descida: rodas girando junto", tapping.Samples.Count(s => s.Wheels.All(w => w.TreadSpeed > s.ForwardSpeed * 0.8f)) / (float)tapping.Samples.Count,
            share => share > 0.95f, "do tempo");

        var drive = Drive("Teclado e controle");
        TruckCommands At(float time) => drive.Samples.First(s => s.Time >= time).Commands;
        void Expect(string what, float time, Func<TruckCommands, float> read, float from, float to) =>
            Check($"Controles: {what}", read(At(time)), v => v >= from && v <= to, $"aos {time:0.0} s");
        Func<TruckCommands, float> throttle = c => c.Throttle, brake = c => c.Brake, steering = c => c.Steering,
            reverse = c => c.Reverse ? 1 : 0, gear = c => c.ManualGear ?? 0;

        Expect("acelerador do teclado começa aos poucos", 45.1f, throttle, 0.05f, 0.35f);
        Expect("direção do teclado começa aos poucos", 45.1f, steering, 0.05f, 0.35f);
        Expect("acelerador do teclado chega ao fundo", 46.5f, throttle, 1, 1);
        Expect("direção do teclado chega ao fim", 46.5f, steering, 1, 1);
        Expect("soltar as teclas tira o acelerador", 47.9f, throttle, 0, 0);
        Expect("soltar as teclas centra a direção", 47.9f, steering, 0, 0);
        Expect("meio gatilho, sem rampa", 48.1f, throttle, 0.42f, 0.55f);
        Expect("meio analógico, sem rampa", 48.1f, steering, 0.38f, 0.52f);
        Expect("gatilho inteiro", 50.5f, throttle, 1, 1);
        Expect("soltar o controle", 51.5f, throttle, 0, 0);
        Expect("teclado depois do controle, com rampa", 52.1f, throttle, 0.05f, 0.35f);
        Expect("teclado depois do controle, até o fundo", 52.9f, throttle, 1, 1);
        Expect("meio gatilho do freio", 54, brake, 0.42f, 0.55f);
        Expect("freio do teclado começa aos poucos", 55.1f, brake, 0.02f, 0.25f);
        Expect("freio do teclado chega a 100%", 56.4f, brake, 1, 1);
        Expect("freio do teclado solta depressa", 56.7f, brake, 0, 0);
        Expect("seta para a esquerda", 57.9f, steering, -1, -1);
        Expect("analógico para a esquerda", 58.5f, steering, -1, -1);
        Expect("vale o maior: o gatilho", 59.1f, throttle, 0.42f, 0.55f);
        Expect("vale o maior: a tecla", 59.9f, throttle, 1, 1);
        Expect("R liga a ré", 60.5f, reverse, 1, 1);
        Expect("B desliga a ré", 61, reverse, 0, 0);
        Expect("M passa para manual", 61.4f, gear, 1, 1);
        Expect("RB sobe a marcha", 61.8f, gear, 2, 2);
        Expect("E sobe a marcha", 62.2f, gear, 3, 3);
        Expect("LB reduz a marcha", 62.6f, gear, 2, 2);
        Expect("Q reduz a marcha", 63, gear, 1, 1);
        Expect("X volta ao automático", 63.5f, gear, 0, 0);
    }

    private void CheckChaseCamera()
    {
        var openDistance = Driving.CameraDistance;
        var walled = _cameraSamples.Last(s => s.Time < SettledAt);
        var open = _cameraSamples[^1];
        Check("Câmera externa: do lado do caminhão com parede atrás", walled.WallGap, m => m > 0.5f, "m antes do muro");
        Check("Câmera externa: chega mais perto", walled.Behind, m => m < openDistance - 1, "m atrás");
        Check("Câmera externa: volta à distância sem parede", open.Behind, m => Math.Abs(m - openDistance) < 0.1f, "m atrás");
        (float Time, float Angle, float Height, float WallGap) Orbit(float time) => _orbitSamples.First(s => s.Time >= time);
        Check("Câmera ao redor: arrastar com o botão direito mostra o lado", Orbit(OrbitFrom + 1).Angle, a => a is > 45 and < 135, "graus");
        Check("Câmera ao redor: sem o botão, o mouse não move", Math.Abs(Orbit(OrbitFrom + 2.9f).Angle - Orbit(OrbitFrom + 1.9f).Angle), a => a < 0.5f, "graus");
        Check("Câmera ao redor: arrastar para baixo sobe a câmera", Orbit(OrbitFrom + 4.5f).Height - Orbit(OrbitFrom + 2.9f).Height, m => m > 3, "m");
        Check("Câmera ao redor: não passa por cima do caminhão", Math.Abs(Orbit(OrbitFrom + 4.5f).Angle - Orbit(OrbitFrom + 2.9f).Angle), a => a < 5, "graus");
        Check("Câmera ao redor: o analógico direito mostra a frente", _orbitSamples.Where(s => s.Time > OrbitFrom + 5).Max(s => Math.Abs(s.Angle)), a => a > 170, "graus");
        Check("Câmera ao redor: não atravessa o muro", _orbitSamples.Where(s => s.Time > OrbitFrom + 5).Min(s => s.WallGap), m => m > 0.5f, "m antes do muro");
        Check("Câmera ao redor: parado, fica onde foi deixada", Math.Abs(Orbit(OrbitDrivesAt - 0.1f).Angle - Orbit(OrbitFrom + 9.2f).Angle), a => a < 0.5f, "graus");
        Check("Câmera ao redor: andando, volta para trás do caminhão", Math.Abs(_orbitSamples[^1].Angle), a => a < 3, "graus");
        Check("Câmera externa: não esbarra no próprio caminhão", _rampCameraClosest, m => Math.Abs(m - openDistance) < 0.1f, "m atrás");
        Check("Câmera externa: a rampa deixa o caminhão de bico para baixo", Drive("Câmera na rampa").Samples[^1].Basis.Z.Y, y => y > 0.15f, "de inclinação");
    }
}
