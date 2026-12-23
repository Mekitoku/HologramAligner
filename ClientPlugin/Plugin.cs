using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Sandbox;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Blocks;
using Sandbox.Game.Entities.Character;
using Sandbox.Game.Entities.Cube;
using Sandbox.Game.Gui;
using Sandbox.Game.GUI;
using Sandbox.Game.Multiplayer;
using Sandbox.Game.SessionComponents.Clipboard;
using Sandbox.Game.SessionComponents;
using Sandbox.Game.World;
using Sandbox.Graphics.GUI;
using Sandbox.ModAPI;
using VRage;
using VRage.Audio;
using VRage.FileSystem;
using VRage.Game.ModAPI;
using VRage.Input;
using VRage.Plugins;
using VRage.Utils;
using VRageMath;
using IngameProjector = Sandbox.ModAPI.Ingame.IMyProjector;

namespace HologramAligner
{
    /// <summary>
    /// Rotates and moves the hologram of a projector with the block rotation keys and the mouse
    /// wheel. It changes the same settings as the sliders in the terminal, in the same way.
    /// </summary>
    public class Plugin : IHandleInputPlugin
    {
        private const double SearchRange = 100;
        private const double MaxRange = 300;

        // The server drops changes from more than 15 m away. It may see the player slightly behind.
        private const double MaxServerRange = 14;

        private const int FastSteps = 5;

        private static readonly MyStringId[] RotationControls =
        {
            Sandbox.Game.MyControlsSpace.CUBE_ROTATE_VERTICAL_POSITIVE,
            Sandbox.Game.MyControlsSpace.CUBE_ROTATE_VERTICAL_NEGATIVE,
            Sandbox.Game.MyControlsSpace.CUBE_ROTATE_HORISONTAL_POSITIVE,
            Sandbox.Game.MyControlsSpace.CUBE_ROTATE_HORISONTAL_NEGATIVE,
            Sandbox.Game.MyControlsSpace.CUBE_ROTATE_ROLL_POSITIVE,
            Sandbox.Game.MyControlsSpace.CUBE_ROTATE_ROLL_NEGATIVE
        };

        private readonly bool[] _controlWasEnabled = new bool[RotationControls.Length];
        private readonly List<IHitInfo> _hits = new List<IHitInfo>();

        private MyKeys _toggleKey = Settings.DefaultToggleKey;
        private MyProjectorBase _projector;
        private MyHudNotification _hint;
        private bool _disabled;

        public void Init(object gameInstance)
        {
            try
            {
                _toggleKey = Settings.LoadToggleKey(
                    Path.Combine(MyFileSystem.UserDataPath, "HologramAligner.cfg"), Log);
                Log("Loaded, key: " + _toggleKey);
            }
            catch (Exception e)
            {
                Disable(e);
            }
        }

        public void Update()
        {
        }

        public void Dispose()
        {
        }

        /// <summary>Called by the game once per frame, before it handles the input itself.</summary>
        public void HandleInput()
        {
            if (_disabled)
                return;

            try
            {
                if (MySession.Static == null || !MySession.Static.Ready)
                {
                    Stop(null);
                    return;
                }

                if (_projector != null && !CanAlign(_projector, MaxRange))
                    Stop(Text("Hologram alignment ended", "Hologramm ausrichten beendet"));

                // Not while a menu or the chat is open.
                if (!(MyScreenManager.GetScreenWithFocus() is MyGuiScreenGamePlay))
                    return;

                // The keys belong to the block or the pasted grid while one is being placed.
                if (IsPlacing())
                    return;

                if (MyInput.Static.IsNewKeyPressed(_toggleKey) && !IsModifierPressed())
                {
                    Toggle();
                    return;
                }

                if (_projector != null)
                    Align();
            }
            catch (Exception e)
            {
                Disable(e);
            }
        }

        private void Toggle()
        {
            if (_projector != null)
            {
                Stop(Text("Hologram alignment ended", "Hologramm ausrichten beendet"));
                return;
            }

            if (!(MySession.Static.ControlledEntity is MyCharacter))
                return;

            MyProjectorBase projector = FindAimed() ?? FindClosest();
            if (projector == null)
            {
                Notify(Sync.IsServer
                    ? Text("No projector with a hologram nearby, or no access to it",
                        "Kein Projektor mit Hologramm in der Nähe oder kein Zugriff darauf")
                    : Text("No projector with a hologram within reach (15 m on servers), or no access to it",
                        "Kein Projektor mit Hologramm in Reichweite (15 m auf Servern) oder kein Zugriff darauf"));
                return;
            }

            _projector = projector;
            for (int i = 0; i < RotationControls.Length; i++)
                _controlWasEnabled[i] = MyInput.Static.GetGameControl(RotationControls[i])?.IsEnabled ?? true;

            _hint = new MyHudNotification(MyStringId.GetOrCompute("{0}"), MyHudNotificationBase.INFINITE);
            _hint.SetTextFormatArguments(string.Format(
                Text("Aligning hologram: {0}\nRotation keys: rotate | Mouse wheel: move along the view (Shift: {1} blocks) | {2}: done",
                    "Hologramm ausrichten: {0}\nDrehtasten: drehen | Mausrad: in Blickrichtung schieben (Umschalt: {1} Blöcke) | {2}: fertig"),
                projector.CustomName, FastSteps, GetKeyName()));
            MyHud.Notifications.Add(_hint);
        }

        private void Stop(string message)
        {
            if (_projector == null)
                return;

            _projector = null;
            for (int i = 0; i < RotationControls.Length; i++)
                MyInput.Static.SetEnabledOnControl(RotationControls[i], _controlWasEnabled[i]);

            if (_hint != null)
                MyHud.Notifications?.Remove(_hint);
            _hint = null;

            if (message != null)
                Notify(message);
        }

        private void Align()
        {
            MatrixD view = MySector.MainCamera.WorldMatrix;
            MatrixD toLocal = MatrixD.Transpose(_projector.WorldMatrix.GetOrientation());
            Vector3 forward = Vector3D.TransformNormal(view.Forward, toLocal);

            var settings = (IngameProjector)_projector;
            Vector3I offset = settings.ProjectionOffset;
            Vector3I rotation = settings.ProjectionRotation;
            bool changed = false;
            bool withinLimit = true;

            for (int i = 0; i < RotationControls.Length; i++)
            {
                // The game disables the Ctrl variants as long as no block is held.
                MyInput.Static.SetEnabledOnControl(RotationControls[i], true);
                if (!MyInput.Static.IsNewGameControlPressed(RotationControls[i]))
                    continue;

                HologramMath.GetViewAxes(
                    Vector3D.TransformNormal(view.Right, toLocal),
                    Vector3D.TransformNormal(view.Up, toLocal),
                    forward,
                    out Vector3I right, out Vector3I up, out Vector3I ahead);

                // Same directions as for blocks.
                Vector3I axis;
                switch (i)
                {
                    case 0: axis = up; break;
                    case 1: axis = -up; break;
                    case 2: axis = -right; break;
                    case 3: axis = right; break;
                    case 4: axis = -ahead; break;
                    default: axis = ahead; break;
                }

                withinLimit &= HologramMath.Rotate(ref offset, ref rotation,
                    _projector.BlockDefinition.RotationAngleStepDeg, axis, GetPivot());
                changed = true;
            }

            // Alt + wheel is the camera zoom, Ctrl + wheel is used by several tools.
            int wheel = Math.Sign(MyInput.Static.DeltaMouseScrollWheelValue());
            if (wheel != 0 && !MyInput.Static.IsAnyAltKeyPressed() && !MyInput.Static.IsAnyCtrlKeyPressed())
            {
                int steps = MyInput.Static.IsAnyShiftKeyPressed() ? FastSteps : 1;
                withinLimit &= HologramMath.Move(ref offset, HologramMath.ClosestAxis(forward) * (wheel * steps));
                changed = true;
            }

            if (!withinLimit)
            {
                Notify(Text("Limit reached: the game allows an offset of 50 blocks at most",
                    "Grenze erreicht: Das Spiel erlaubt höchstens 50 Blöcke Versatz"));
            }

            if (!changed || (offset == settings.ProjectionOffset && rotation == settings.ProjectionRotation))
                return;

            settings.ProjectionOffset = offset;
            settings.ProjectionRotation = rotation;
            settings.UpdateOffsetAndRotation();
            MyGuiAudio.PlaySound(MyGuiSounds.HudRotateBlock);
        }

        /// <summary>Center of the hologram, relative to the block the game rotates around.</summary>
        private Vector3I GetPivot()
        {
            MyCubeGrid grid = _projector.ProjectedGrid;
            Vector3I center = (grid.Min + grid.Max) / 2;

            // See MyProjectorClipboard.UpdateGridTransformations: scaled holograms rotate around the grid origin.
            return _projector.AllowScaling ? center : center - grid.CubeBlocks.First().Position;
        }

        private static bool CanAlign(MyProjectorBase projector, double range)
        {
            return !projector.Closed && !projector.MarkedForClose &&
                   MySession.Static.ControlledEntity is MyCharacter character &&
                   Vector3D.DistanceSquared(character.PositionComp.GetPosition(),
                       projector.PositionComp.GetPosition()) < range * range &&
                   (Sync.IsServer || IsInServerRange(projector.CubeGrid, character.PositionComp.GetPosition())) &&
                   ((IngameProjector)projector).IsProjecting &&
                   projector.ProjectedGrid != null && projector.ProjectedGrid.CubeBlocks.Count > 0 &&
                   projector.BlockDefinition.RotationAngleStepDeg > 0 &&
                   90 % projector.BlockDefinition.RotationAngleStepDeg == 0 &&
                   projector.HasLocalPlayerAccess();
        }

        /// <summary>
        /// Same rule as MyReplicableRightsValidator.GetAccess, without the access through antennas.
        /// Otherwise the hologram would move for this player only.
        /// </summary>
        private static bool IsInServerRange(MyCubeGrid projectorGrid, Vector3D position)
        {
            var group = MyCubeGridGroups.Static.Logical.GetGroup(projectorGrid);
            if (group == null)
                return IsCloseTo(projectorGrid, position);

            foreach (var node in group.Nodes)
            {
                if (IsCloseTo(node.NodeData, position))
                    return true;
            }
            return false;
        }

        private static bool IsCloseTo(MyCubeGrid grid, Vector3D position)
        {
            return grid.PositionComp.WorldAABB.DistanceSquared(position) <= MaxServerRange * MaxServerRange;
        }

        private MyProjectorBase FindAimed()
        {
            MatrixD view = MySector.MainCamera.WorldMatrix;
            Vector3D end = view.Translation + view.Forward * SearchRange;

            _hits.Clear();
            MyAPIGateway.Physics.CastRay(view.Translation, end, _hits);
            MyCubeGrid grid = _hits.Select(hit => hit.HitEntity).FirstOrDefault(e => !(e is MyCharacter)) as MyCubeGrid;
            _hits.Clear();

            Vector3I? cell = grid?.RayCastBlocks(view.Translation, end);
            var projector = cell == null ? null : grid.GetCubeBlock(cell.Value)?.FatBlock as MyProjectorBase;
            return projector != null && CanAlign(projector, SearchRange) ? projector : null;
        }

        private static MyProjectorBase FindClosest()
        {
            Vector3D position = MySession.Static.ControlledEntity.Entity.PositionComp.GetPosition();
            MyProjectorBase closest = null;
            double closestDistance = double.MaxValue;

            foreach (var entity in MyEntities.GetEntities())
            {
                // Holograms can contain projectors, too.
                if (!(entity is MyCubeGrid grid) || grid.IsPreview || grid.Physics == null)
                    continue;

                foreach (MyProjectorBase projector in grid.GetFatBlocks<MyProjectorBase>())
                {
                    double distance = Vector3D.DistanceSquared(position, projector.PositionComp.GetPosition());
                    if (distance < closestDistance && CanAlign(projector, SearchRange))
                    {
                        closest = projector;
                        closestDistance = distance;
                    }
                }
            }
            return closest;
        }

        private static bool IsPlacing()
        {
            return MyCubeBuilder.Static?.IsActivated == true ||
                   MyClipboardComponent.Static?.IsActive == true ||
                   MySessionComponentVoxelHand.Static?.Enabled == true;
        }

        private static bool IsModifierPressed()
        {
            return MyInput.Static.IsAnyCtrlKeyPressed() || MyInput.Static.IsAnyShiftKeyPressed() ||
                   MyInput.Static.IsAnyAltKeyPressed();
        }

        private static string Text(string english, string german)
        {
            return MySandboxGame.Config?.Language == MyLanguagesEnum.German ? german : english;
        }

        private string GetKeyName()
        {
            // The game translates the word "pipe" here, which nobody finds on a keyboard.
            if (_toggleKey == MyKeys.OemPipe)
                return Text("\\", "^");

            string name = MyInput.Static.GetKeyName(_toggleKey);
            return string.IsNullOrEmpty(name) ? _toggleKey.ToString() : name;
        }

        private static void Notify(string text)
        {
            var notification = new MyHudNotification(MyStringId.GetOrCompute("{0}"), 2500);
            notification.SetTextFormatArguments(text);
            MyHud.Notifications?.Add(notification);
        }

        /// <summary>Turns the plugin off instead of crashing the game, for example after a game update.</summary>
        private void Disable(Exception e)
        {
            _disabled = true;
            Log("Disabled because of an error: " + e);
            try
            {
                Stop(null);
            }
            catch (Exception)
            {
                // The first error is the one that matters and it is logged already.
            }
        }

        private static void Log(string text)
        {
            MyLog.Default?.WriteLineAndConsole("[HologramAligner] " + text);
        }
    }
}
