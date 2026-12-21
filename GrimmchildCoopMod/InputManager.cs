using InControl;
using UnityEngine;
using System.Collections.Generic;

namespace GrimmchildCoopMod
{
    public static class InputManager
    {
        private const float DeadZone = 0.2f;

        private static InputDevice player1Device;
        private static InputDevice player2Device;
        private static bool previousAttackPressed;
        private static InputDevice previousAttackDevice;
        private static bool attackPressedThisFrame;

        

        private static bool devicesAssigned;

        public static bool AssignDevices()
        {
            List<InputDevice> devices =
                new List<InputDevice>();

            foreach (InputDevice device in
                     InControl.InputManager.Devices)
            {
                if (device != null &&
                    device != InputDevice.Null &&
                    device.IsAttached)
                {
                    devices.Add(device);
                }
            }

            if (devices.Count == 0)
            {
                if (devicesAssigned)
                {
                    ResetDevices();

                    Modding.Logger.Log(
                        "[GrimmchildCoopMod] No controllers connected.");
                }

                return false;
            }

            InputDevice newKnightDevice;
            InputDevice newGrimmchildDevice;

            if (devices.Count == 1)
            {
                newKnightDevice = InputDevice.Null;
                newGrimmchildDevice = devices[0];
            }
            else
            {
                
                int grimmchildIndex =
                    GrimmchildCoopMod.Settings.GrimmchildController;

                if (grimmchildIndex < 0 ||
                    grimmchildIndex > 1)
                {
                    grimmchildIndex = 1;
                }

                int knightIndex =
                    grimmchildIndex == 0 ? 1 : 0;

                newKnightDevice = devices[knightIndex];
                newGrimmchildDevice = devices[grimmchildIndex];
            }

            
            if (devicesAssigned &&
                object.ReferenceEquals(
                    player1Device,
                    newKnightDevice) &&
                object.ReferenceEquals(
                    player2Device,
                    newGrimmchildDevice))
            {
                return true;
            }

            player1Device = newKnightDevice;
            player2Device = newGrimmchildDevice;
            devicesAssigned = true;

            previousAttackPressed = false;
            previousAttackDevice = null;
            attackPressedThisFrame = false;

            if (devices.Count == 1)
            {
                Modding.Logger.Log(
                    "[GrimmchildCoopMod] Single controller mode: " +
                    "Knight = Keyboard, Grimmchild = " +
                    player2Device.Name);
            }
            else
            {
                Modding.Logger.Log(
                    "[GrimmchildCoopMod] Dual controller mode: " +
                    "Knight = " + player1Device.Name +
                    ", Grimmchild = " + player2Device.Name);
            }

            return true;
        }

        public static InputDevice GetPlayer1Device()
        {
            AssignDevices();
            return player1Device;
        }

        public static InputDevice GetPlayer2Device()
        {
            AssignDevices();
            return player2Device;
        }

        public static Vector2 GetMovement()
        {
            InputDevice device = GetPlayer2Device();

            if (device == null)
                return Vector2.zero;

            float x = device.LeftStickX.Value;
            float y = device.LeftStickY.Value;

            if (Mathf.Abs(x) < DeadZone)
                x = 0f;

            if (Mathf.Abs(y) < DeadZone)
                y = 0f;

            return new Vector2(x, y);
        }

        public static bool AttackWasPressed()
        {
            return attackPressedThisFrame;
        }
        public static void ResetDevices()
        {
            player1Device = null;
            player2Device = null;
            devicesAssigned = false;

            previousAttackPressed = false;
            previousAttackDevice = null;
            attackPressedThisFrame = false;
        }

        public static void UpdateAttackState()
        {
            InputDevice device = GetPlayer2Device();

            if (device == null)
            {
                previousAttackPressed = false;
                previousAttackDevice = null;
                attackPressedThisFrame = false;
                return;
            }

            if (!object.ReferenceEquals(
                previousAttackDevice,
                device))
            {
                previousAttackDevice = device;

                previousAttackPressed =
                    device.Action3.IsPressed;

                attackPressedThisFrame = false;

                return;
            }

            bool currentlyPressed =
                device.Action3.IsPressed;

            attackPressedThisFrame =
                currentlyPressed &&
                !previousAttackPressed;

            previousAttackPressed =
                currentlyPressed;
        }

        public static bool KnightQuickMapIsPressed()
        {
            if (InputHandler.Instance == null ||
                InputHandler.Instance.inputActions == null)
            {
                return false;
            }

            return InputHandler.Instance
                .inputActions
                .quickMap
                .IsPressed;
        }

        public static int GetConnectedControllerCount()
        {
            int count = 0;

            foreach (InputDevice device in
                     InControl.InputManager.Devices)
            {
                if (device != null &&
                    device != InputDevice.Null &&
                    device.IsAttached)
                {
                    count++;
                }
            }

            return count;
        }

        public static string[] GetConnectedControllerNames()
        {
            List<string> names = new List<string>();

            foreach (InputDevice device in
                     InControl.InputManager.Devices)
            {
                if (device == null ||
                    device == InputDevice.Null ||
                    !device.IsAttached)
                {
                    continue;
                }

                string deviceName =
                    string.IsNullOrEmpty(device.Name)
                        ? "Unknown Controller"
                        : device.Name;

                names.Add(deviceName);
            }

            return names.ToArray();
        }
    }
}
