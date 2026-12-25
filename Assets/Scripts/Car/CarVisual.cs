using UnityEngine;

namespace ApexFormula
{
    /// <summary>
    /// Animates every moving & emissive detail on a 3D Formula car:
    /// wheel spin + front steering, animated DRS flap, driver steering wheel + RPM LEDs,
    /// glowing carbon brake discs, FIA rear rain/ERS strobe light, ERS exhaust plasma,
    /// progressive wing damage tilt/scuffing, and wet-weather clearcoat sheen.
    /// </summary>
    public class CarVisual : MonoBehaviour
    {
        public Transform[] WheelSpins;        // 0:FL, 1:FR, 2:RL, 3:RR
        public Transform[] FrontSteerPivots;  // 0:FL, 1:FR
        public Transform DrsFlap;
        public Transform FrontWingGroup;
        public Transform SteeringWheel;
        public Renderer RearRainLight;
        public Renderer ExhaustGlow;
        public Renderer[] BrakeDiscs;
        public Renderer[] PaintRenderers;
        public Renderer[] WheelLedDots;

        private Material brakeDiscMat;
        private Material rainLightMat;
        private Material exhaustMat;
        private float wheelSpinAngle;
        private float drsCurrent;
        private float brakeHeat;
        private float strobeTimer;

        public void InitMaterials(Material discMat, Material rainMat, Material exhMat)
        {
            brakeDiscMat = discMat;
            rainLightMat = rainMat;
            exhaustMat = exhMat;
        }

        public void UpdateVisuals(float speedMs, float steerInput, bool braking, bool drsOpen,
            bool ersActive, bool rain, float rpm01, float damage01, float dt)
        {
            // 1. Wheel spin & front wheel Ackerman steering
            float wheelRadius = 0.34f;
            wheelSpinAngle = (wheelSpinAngle + (speedMs / wheelRadius) * Mathf.Rad2Deg * dt) % 360f;
            if (WheelSpins != null)
            {
                for (int i = 0; i < WheelSpins.Length; i++)
                {
                    if (WheelSpins[i] != null)
                        WheelSpins[i].localRotation = Quaternion.Euler(wheelSpinAngle, 0f, 0f);
                }
            }

            float steerDeg = Mathf.Clamp(steerInput, -1f, 1f) * 26f;
            if (FrontSteerPivots != null)
            {
                for (int i = 0; i < FrontSteerPivots.Length; i++)
                {
                    if (FrontSteerPivots[i] != null)
                        FrontSteerPivots[i].localRotation = Quaternion.Euler(0f, steerDeg, 0f);
                }
            }

            // 2. Cockpit F1 steering wheel rotation + live RPM shift LEDs
            if (SteeringWheel != null)
            {
                SteeringWheel.localRotation = Quaternion.Euler(18f, 0f, -steerDeg * 2.1f);
            }
            if (WheelLedDots != null)
            {
                for (int i = 0; i < WheelLedDots.Length; i++)
                {
                    if (WheelLedDots[i] == null) continue;
                    float thresh = 0.45f + (i / (float)WheelLedDots.Length) * 0.52f;
                    WheelLedDots[i].enabled = rpm01 >= thresh;
                }
            }

            // 3. Smooth hydraulic DRS rear wing flap
            drsCurrent = Mathf.MoveTowards(drsCurrent, drsOpen ? 1f : 0f, dt * 8f);
            if (DrsFlap != null)
            {
                DrsFlap.localRotation = Quaternion.Euler(-drsCurrent * 32f, 0f, 0f);
            }

            // 4. Glowing carbon-ceramic brake discs under heavy deceleration
            float targetHeat = (braking && speedMs > 18f) ? 1f : 0f;
            brakeHeat = Mathf.MoveTowards(brakeHeat, targetHeat, dt * (targetHeat > brakeHeat ? 4.5f : 1.4f));
            if (brakeDiscMat != null)
            {
                Color c = Color.Lerp(new Color(0.18f, 0.19f, 0.21f), new Color(3.4f, 0.85f, 0.12f), brakeHeat);
                brakeDiscMat.color = c;
            }

            // 5. Rear FIA rain / ERS harvesting strobe light
            strobeTimer += dt * (rain ? 6.5f : 3.5f);
            bool lightOn = braking || (rain && Mathf.Sin(strobeTimer * Mathf.PI * 2f) > 0f);
            if (rainLightMat != null)
            {
                rainLightMat.color = lightOn ? new Color(3.6f, 0.12f, 0.10f) : new Color(0.22f, 0.04f, 0.04f);
            }

            // 6. ERS electric plasma exhaust glow
            if (exhaustMat != null)
            {
                Color ex = ersActive
                    ? new Color(0.35f, 2.2f, 3.6f)
                    : Color.Lerp(new Color(0.12f, 0.12f, 0.14f), new Color(1.4f, 0.45f, 0.12f), Mathf.Clamp01((rpm01 - 0.82f) * 5.5f));
                exhaustMat.color = ex;
            }

            // 7. Progressive wing damage tilt & shader scuffing
            if (FrontWingGroup != null)
            {
                float droop = damage01 > 0.25f ? (damage01 - 0.25f) * 9.5f : 0f;
                FrontWingGroup.localRotation = Quaternion.Euler(0f, 0f, droop);
            }
            if (PaintRenderers != null)
            {
                for (int i = 0; i < PaintRenderers.Length; i++)
                {
                    if (PaintRenderers[i] != null && PaintRenderers[i].material.HasProperty("_Damage"))
                    {
                        PaintRenderers[i].material.SetFloat("_Damage", damage01);
                        PaintRenderers[i].material.SetFloat("_Wetness", rain ? 0.85f : 0f);
                    }
                }
            }
        }
    }
}
