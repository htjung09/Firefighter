using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.XR;
using CommonUsages = UnityEngine.XR.CommonUsages;
#endif

namespace Firefighter
{
    internal sealed class TrainingRig
    {
        private readonly List<XRInputSubsystem> subsystems = new();
        private readonly Camera view;
        private XRInputSubsystem active;
        private float floorOffset;
        private float retryTrackingAt;
        private bool hadHeadPose;

        public bool Immersive { get; private set; }
        public bool RightTracked { get; private set; }
        public bool LeftTracked { get; private set; }
        public bool Trigger { get; private set; }
        public bool LeftGrip { get; private set; }
        public bool RightGrip { get; private set; }
        public bool Exit { get; private set; }
        public bool Recenter { get; private set; }
        public Vector3 RightPosition { get; private set; }
        public Quaternion RightRotation { get; private set; }
        public Vector3 LeftPosition { get; private set; }
        public Vector3 ThrowVelocity { get; private set; }
        public Ray Pointer { get; private set; }
        public Camera View => view;

        public TrainingRig(Camera camera)
        {
            view = camera;
            view.clearFlags = CameraClearFlags.SolidColor;
            view.nearClipPlane = .035f;
            view.farClipPlane = 55f;
            view.fieldOfView = 54f;
            view.allowHDR = false;
            view.allowMSAA = true;
            ConfigureDesktop();
        }

        public void ConfigureDesktop()
        {
            view.transform.SetPositionAndRotation(new Vector3(0, 1.52f, 0), Quaternion.Euler(5, 0, 0));
            view.backgroundColor = new Color(.055f, .075f, .115f, 1);
        }

        public void BeforeRender()
        {
            if (!Immersive || !Pose(XRNode.Head, out var position, out var rotation))
                return;

            hadHeadPose = true;
            view.transform.SetPositionAndRotation(position + Vector3.up * floorOffset, rotation);
        }

        public void Poll(float dt)
        {
            if (Time.unscaledTime >= retryTrackingAt)
            {
                retryTrackingAt = Time.unscaledTime + .45f;
                CheckTrackingOrigin();
            }

            if (Immersive)
            {
                BeforeRender();
                PollControllers(dt);
                return;
            }

            PollDesktop(dt);
        }

        private void CheckTrackingOrigin()
        {
            SubsystemManager.GetSubsystems(subsystems);
            XRInputSubsystem next = subsystems.Find(subsystem => subsystem.running);
            if (next == active)
                return;

            active = next;
            Immersive = active != null;
            RightTracked = false;
            LeftTracked = false;
            hadHeadPose = false;
            ThrowVelocity = Vector3.zero;
            floorOffset = 0f;
            if (!Immersive)
            {
                ConfigureDesktop();
                return;
            }

            active.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor);
            if (active.GetTrackingOriginMode() != TrackingOriginModeFlags.Floor)
                floorOffset = 1.5f;
            view.backgroundColor = Color.clear;
            BeforeRender();
        }

        public bool CanPlace => !Immersive || hadHeadPose;

        private void PollControllers(float dt)
        {
            Vector3 previousRight = RightPosition;
            bool wasTracking = RightTracked;
            RightTracked = Pose(XRNode.RightHand, out var right, out var rotation);
            LeftTracked = Pose(XRNode.LeftHand, out var left, out _);
            RightPosition = right + Vector3.up * floorOffset;
            RightRotation = rotation;
            LeftPosition = left + Vector3.up * floorOffset;
            Pointer = RightTracked
                ? new Ray(RightPosition, RightRotation * Vector3.forward)
                : new Ray(view.transform.position, view.transform.forward);
            Trigger = RightTracked && Button(XRNode.RightHand, CommonUsages.triggerButton, "triggerPressed", CommonUsages.trigger);
            RightGrip = RightTracked && Button(XRNode.RightHand, CommonUsages.gripButton, "gripPressed", CommonUsages.grip);
            LeftGrip = LeftTracked && Button(XRNode.LeftHand, CommonUsages.gripButton, "gripPressed", CommonUsages.grip);
            Exit = RightTracked && Button(XRNode.RightHand, CommonUsages.secondaryButton, "secondaryButton");
            Recenter = RightTracked && Button(XRNode.RightHand, CommonUsages.primaryButton, "primaryButton");

            var device = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            Vector3 estimated = wasTracking && dt > 0 ? (RightPosition - previousRight) / dt : Vector3.zero;
            ThrowVelocity = !RightTracked
                ? Vector3.zero
                : device.TryGetFeatureValue(CommonUsages.deviceVelocity, out Vector3 native) && native.sqrMagnitude > .01f
                    ? native
                    : Vector3.Lerp(ThrowVelocity, estimated, 1f - Mathf.Exp(-24f * dt));
        }

        private void PollDesktop(float dt)
        {
            Vector2 mouse;
#if ENABLE_INPUT_SYSTEM
            var pointer = Mouse.current;
            var keys = Keyboard.current;
            mouse = pointer != null ? pointer.position.ReadValue() : new Vector2(Screen.width / 2f, Screen.height / 2f);
            Trigger = pointer != null && pointer.leftButton.isPressed;
            LeftGrip = keys != null && keys.pKey.isPressed;
            RightGrip = pointer != null && pointer.rightButton.isPressed;
            Exit = keys != null && keys.escapeKey.isPressed;
            Recenter = keys != null && keys.rKey.isPressed;
#elif ENABLE_LEGACY_INPUT_MANAGER
            mouse = Input.mousePosition;
            Trigger = Input.GetMouseButton(0);
            LeftGrip = Input.GetKey(KeyCode.P);
            RightGrip = Input.GetMouseButton(1);
            Exit = Input.GetKey(KeyCode.Escape);
            Recenter = Input.GetKey(KeyCode.R);
#else
            mouse = new Vector2(Screen.width / 2f, Screen.height / 2f);
#endif
            Pointer = view.ScreenPointToRay(mouse);
            RightTracked = true;
            LeftTracked = true;
            Vector3 previousRight = RightPosition;
            RightPosition = view.transform.TransformPoint(new Vector3(.36f, -.38f, .67f));
            RightRotation = Quaternion.LookRotation(Pointer.GetPoint(2.5f) - RightPosition, Vector3.up);
            LeftPosition = RightPosition + Vector3.left * .15f;
            ThrowVelocity = dt > 0f ? (RightPosition - previousRight) / dt : Vector3.zero;
        }

        private static bool Pose(XRNode node, out Vector3 position, out Quaternion rotation)
        {
            var device = InputDevices.GetDeviceAtXRNode(node);
            bool tracked = !device.TryGetFeatureValue(CommonUsages.isTracked, out bool state) || state;
            bool hasPosition = device.TryGetFeatureValue(CommonUsages.devicePosition, out position);
            bool hasRotation = device.TryGetFeatureValue(CommonUsages.deviceRotation, out rotation);
            if (tracked && hasPosition && hasRotation)
                return true;

#if ENABLE_INPUT_SYSTEM && ENABLE_VR
            var fallback = FindInputDevice(node);
            if (fallback != null && fallback.isTracked.isPressed)
            {
                position = fallback.devicePosition.ReadValue();
                rotation = fallback.deviceRotation.ReadValue();
                return true;
            }
#endif
            position = Vector3.zero;
            rotation = Quaternion.identity;
            return false;
        }

        private static bool Button(XRNode hand, InputFeatureUsage<bool> usage, string control,
            InputFeatureUsage<float> axis = default)
        {
            var device = InputDevices.GetDeviceAtXRNode(hand);
            if (device.TryGetFeatureValue(usage, out bool value))
                return value;
            if (axis.name != null && device.TryGetFeatureValue(axis, out float strength))
                return strength > .64f;
#if ENABLE_INPUT_SYSTEM && ENABLE_VR
            return FindInputDevice(hand)?.TryGetChildControl<ButtonControl>(control)?.isPressed == true;
#else
            return false;
#endif
        }

#if ENABLE_INPUT_SYSTEM && ENABLE_VR
        private static TrackedDevice FindInputDevice(XRNode node)
        {
            if (node == XRNode.Head)
                return InputSystem.GetDevice<XRHMD>();
            var usage = node == XRNode.LeftHand ? UnityEngine.InputSystem.CommonUsages.LeftHand :
                UnityEngine.InputSystem.CommonUsages.RightHand;
            return InputSystem.GetDevice<XRController>(usage);
        }
#endif

        public void Pulse(float intensity, float seconds, XRNode hand = XRNode.RightHand)
        {
            if (!Immersive)
                return;

            var controller = InputDevices.GetDeviceAtXRNode(hand);
            if (controller.TryGetHapticCapabilities(out var capabilities) && capabilities.supportsImpulse)
                controller.SendHapticImpulse(0, intensity, seconds);
        }
    }
}
