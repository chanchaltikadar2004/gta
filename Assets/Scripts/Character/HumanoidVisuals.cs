using UnityEngine;

namespace GtaCity
{
    public enum CharacterRole
    {
        Player,
        Civilian,
        Thug,
        Police
    }

    /// <summary>
    /// Procedural articulated humanoid character rig & animation driver (walk, sprint, punch, kick, aim, sit, ragdoll-collapse).
    /// </summary>
    public class HumanoidVisuals : MonoBehaviour
    {
        public Transform VisualRoot { get; private set; }
        public Transform HeadPivot { get; private set; }
        public Transform TorsoPivot { get; private set; }
        public Transform LeftArmPivot { get; private set; }
        public Transform RightArmPivot { get; private set; }
        public Transform LeftLegPivot { get; private set; }
        public Transform RightLegPivot { get; private set; }
        public Transform MuzzlePoint { get; private set; }
        public GameObject PistolObject { get; private set; }

        private float _walkCycle;
        private float _attackTimer;
        private int _attackCombo;
        private bool _isDead;
        private bool _isSeated;
        private float _hitFlashTimer;

        private Renderer[] _renderers;
        private Material _torsoMat;
        private Color _originalTorsoColor;

        public void BuildRig(CharacterRole role, Color shirtColor, Color pantsColor)
        {
            if (VisualRoot != null) return;

            VisualRoot = new GameObject("VisualRig").transform;
            VisualRoot.SetParent(transform, false);
            VisualRoot.localPosition = Vector3.zero;

            var skinMat = GameUtils.CreateLitMaterial(
                role == CharacterRole.Thug ? new Color(0.72f, 0.54f, 0.42f) : new Color(0.87f, 0.70f, 0.56f),
                0.25f);
            _originalTorsoColor = shirtColor;
            _torsoMat = GameUtils.CreateLitMaterial(shirtColor, 0.35f);
            var pantsMat = GameUtils.CreateLitMaterial(pantsColor, 0.25f);
            var shoeMat = GameUtils.CreateLitMaterial(new Color(0.12f, 0.12f, 0.14f), 0.4f);
            var darkMat = GameUtils.CreateLitMaterial(new Color(0.08f, 0.08f, 0.10f), 0.7f, 0.3f);
            var gunMat = GameUtils.CreateLitMaterial(new Color(0.18f, 0.20f, 0.22f), 0.65f, 0.75f);

            // Legs
            LeftLegPivot = new GameObject("LeftLegPivot").transform;
            LeftLegPivot.SetParent(VisualRoot, false);
            LeftLegPivot.localPosition = new Vector3(-0.14f, 0.85f, 0f);
            GameUtils.CreatePart("LeftLeg", PrimitiveType.Cube, LeftLegPivot, new Vector3(0f, -0.38f, 0f), new Vector3(0.20f, 0.76f, 0.22f), pantsMat);
            GameUtils.CreatePart("LeftShoe", PrimitiveType.Cube, LeftLegPivot, new Vector3(0f, -0.78f, 0.05f), new Vector3(0.21f, 0.12f, 0.30f), shoeMat);

            RightLegPivot = new GameObject("RightLegPivot").transform;
            RightLegPivot.SetParent(VisualRoot, false);
            RightLegPivot.localPosition = new Vector3(0.14f, 0.85f, 0f);
            GameUtils.CreatePart("RightLeg", PrimitiveType.Cube, RightLegPivot, new Vector3(0f, -0.38f, 0f), new Vector3(0.20f, 0.76f, 0.22f), pantsMat);
            GameUtils.CreatePart("RightShoe", PrimitiveType.Cube, RightLegPivot, new Vector3(0f, -0.78f, 0.05f), new Vector3(0.21f, 0.12f, 0.30f), shoeMat);

            // Torso
            TorsoPivot = new GameObject("TorsoPivot").transform;
            TorsoPivot.SetParent(VisualRoot, false);
            TorsoPivot.localPosition = new Vector3(0f, 0.88f, 0f);
            GameUtils.CreatePart("Torso", PrimitiveType.Cube, TorsoPivot, new Vector3(0f, 0.32f, 0f), new Vector3(0.50f, 0.64f, 0.28f), _torsoMat);

            if (role == CharacterRole.Police)
            {
                var badgeMat = GameUtils.CreateEmissiveMaterial(new Color(0.95f, 0.82f, 0.2f), new Color(0.95f, 0.8f, 0.1f), 0.7f);
                GameUtils.CreatePart("Badge", PrimitiveType.Cube, TorsoPivot, new Vector3(0.13f, 0.44f, 0.15f), new Vector3(0.09f, 0.09f, 0.03f), badgeMat);
            }

            // Head
            HeadPivot = new GameObject("HeadPivot").transform;
            HeadPivot.SetParent(TorsoPivot, false);
            HeadPivot.localPosition = new Vector3(0f, 0.66f, 0f);
            GameUtils.CreatePart("Head", PrimitiveType.Sphere, HeadPivot, new Vector3(0f, 0.18f, 0f), new Vector3(0.36f, 0.38f, 0.36f), skinMat);

            if (role == CharacterRole.Player)
            {
                // Cool GTA shades + hair
                GameUtils.CreatePart("Shades", PrimitiveType.Cube, HeadPivot, new Vector3(0f, 0.20f, 0.17f), new Vector3(0.28f, 0.07f, 0.06f), darkMat);
                GameUtils.CreatePart("Hair", PrimitiveType.Cube, HeadPivot, new Vector3(0f, 0.35f, -0.02f), new Vector3(0.34f, 0.10f, 0.34f), darkMat);
            }
            else if (role == CharacterRole.Police)
            {
                var capMat = GameUtils.CreateLitMaterial(new Color(0.10f, 0.18f, 0.38f), 0.4f);
                GameUtils.CreatePart("PoliceCap", PrimitiveType.Cube, HeadPivot, new Vector3(0f, 0.36f, 0.02f), new Vector3(0.38f, 0.12f, 0.38f), capMat);
                GameUtils.CreatePart("CapVisor", PrimitiveType.Cube, HeadPivot, new Vector3(0f, 0.31f, 0.22f), new Vector3(0.32f, 0.03f, 0.14f), darkMat);
            }
            else if (role == CharacterRole.Thug)
            {
                var bandanaMat = GameUtils.CreateLitMaterial(new Color(0.75f, 0.12f, 0.15f), 0.2f);
                GameUtils.CreatePart("Bandana", PrimitiveType.Cube, HeadPivot, new Vector3(0f, 0.33f, 0f), new Vector3(0.37f, 0.10f, 0.37f), bandanaMat);
            }

            // Arms
            LeftArmPivot = new GameObject("LeftArmPivot").transform;
            LeftArmPivot.SetParent(TorsoPivot, false);
            LeftArmPivot.localPosition = new Vector3(-0.34f, 0.56f, 0f);
            GameUtils.CreatePart("LeftArmUpper", PrimitiveType.Cube, LeftArmPivot, new Vector3(0f, -0.18f, 0f), new Vector3(0.16f, 0.34f, 0.16f), _torsoMat);
            GameUtils.CreatePart("LeftArmLower", PrimitiveType.Cube, LeftArmPivot, new Vector3(0f, -0.46f, 0f), new Vector3(0.14f, 0.26f, 0.14f), skinMat);

            RightArmPivot = new GameObject("RightArmPivot").transform;
            RightArmPivot.SetParent(TorsoPivot, false);
            RightArmPivot.localPosition = new Vector3(0.34f, 0.56f, 0f);
            GameUtils.CreatePart("RightArmUpper", PrimitiveType.Cube, RightArmPivot, new Vector3(0f, -0.18f, 0f), new Vector3(0.16f, 0.34f, 0.16f), _torsoMat);
            GameUtils.CreatePart("RightArmLower", PrimitiveType.Cube, RightArmPivot, new Vector3(0f, -0.46f, 0f), new Vector3(0.14f, 0.26f, 0.14f), skinMat);

            // Pistol attached to Right Hand
            PistolObject = new GameObject("PistolMesh");
            PistolObject.transform.SetParent(RightArmPivot, false);
            PistolObject.transform.localPosition = new Vector3(0f, -0.58f, 0.16f);
            GameUtils.CreatePart("Slide", PrimitiveType.Cube, PistolObject.transform, new Vector3(0f, 0.04f, 0.08f), new Vector3(0.06f, 0.07f, 0.24f), gunMat);
            GameUtils.CreatePart("Grip", PrimitiveType.Cube, PistolObject.transform, new Vector3(0f, -0.04f, 0f), new Vector3(0.05f, 0.13f, 0.07f), darkMat);

            MuzzlePoint = new GameObject("MuzzlePoint").transform;
            MuzzlePoint.SetParent(PistolObject.transform, false);
            MuzzlePoint.localPosition = new Vector3(0f, 0.04f, 0.22f);

            PistolObject.SetActive(false);

            _renderers = VisualRoot.GetComponentsInChildren<Renderer>(true);
        }

        public void SetPistolVisible(bool visible)
        {
            if (PistolObject != null)
                PistolObject.SetActive(visible);
        }

        public void TriggerAttackAnim(int comboIndex)
        {
            _attackCombo = comboIndex % 3;
            _attackTimer = 0.26f;
        }

        public void TriggerHitFlash()
        {
            _hitFlashTimer = 0.14f;
            if (_torsoMat != null)
                _torsoMat.color = new Color(1f, 0.32f, 0.32f);
        }

        public void SetSeated(bool seated)
        {
            _isSeated = seated;
        }

        public void SetVisible(bool visible)
        {
            if (VisualRoot != null)
                VisualRoot.gameObject.SetActive(visible);
        }

        public void SetDead(bool dead)
        {
            _isDead = dead;
            if (VisualRoot == null) return;
            if (dead)
            {
                VisualRoot.localRotation = Quaternion.Euler(86f, 0f, 12f);
                VisualRoot.localPosition = new Vector3(0f, 0.22f, 0f);
            }
            else
            {
                VisualRoot.localRotation = Quaternion.identity;
                VisualRoot.localPosition = Vector3.zero;
            }
        }

        public void UpdateAnimation(float moveSpeed, bool isSprinting, bool isAiming, float dt)
        {
            if (VisualRoot == null) return;

            if (_hitFlashTimer > 0f)
            {
                _hitFlashTimer -= dt;
                if (_hitFlashTimer <= 0f && _torsoMat != null)
                    _torsoMat.color = _originalTorsoColor;
            }

            if (_isDead) return;

            if (_isSeated)
            {
                LeftLegPivot.localRotation = Quaternion.Euler(-85f, 0f, 0f);
                RightLegPivot.localRotation = Quaternion.Euler(-85f, 0f, 0f);
                LeftArmPivot.localRotation = Quaternion.Euler(-55f, 10f, 0f);
                RightArmPivot.localRotation = Quaternion.Euler(-55f, -10f, 0f);
                TorsoPivot.localRotation = Quaternion.identity;
                return;
            }

            if (_attackTimer > 0f)
                _attackTimer -= dt;

            if (moveSpeed > 0.2f)
            {
                float freq = isSprinting ? 13f : 8.5f;
                float amp = isSprinting ? 46f : 30f;
                _walkCycle += dt * freq;
                float swing = Mathf.Sin(_walkCycle) * amp;

                LeftLegPivot.localRotation = Quaternion.Euler(swing, 0f, 0f);
                RightLegPivot.localRotation = Quaternion.Euler(-swing, 0f, 0f);
                LeftArmPivot.localRotation = Quaternion.Euler(-swing * 0.8f, 0f, 0f);

                if (!isAiming && _attackTimer <= 0f)
                    RightArmPivot.localRotation = Quaternion.Euler(swing * 0.8f, 0f, 0f);

                TorsoPivot.localPosition = new Vector3(0f, 0.88f + Mathf.Abs(Mathf.Sin(_walkCycle)) * 0.04f, 0f);
            }
            else
            {
                _walkCycle += dt * 2f;
                float breathe = Mathf.Sin(_walkCycle) * 1.5f;
                LeftLegPivot.localRotation = Quaternion.Lerp(LeftLegPivot.localRotation, Quaternion.identity, dt * 12f);
                RightLegPivot.localRotation = Quaternion.Lerp(RightLegPivot.localRotation, Quaternion.identity, dt * 12f);
                LeftArmPivot.localRotation = Quaternion.Lerp(LeftArmPivot.localRotation, Quaternion.Euler(breathe, 0f, 3f), dt * 10f);
                if (!isAiming && _attackTimer <= 0f)
                    RightArmPivot.localRotation = Quaternion.Lerp(RightArmPivot.localRotation, Quaternion.Euler(-breathe, 0f, -3f), dt * 10f);
                TorsoPivot.localPosition = new Vector3(0f, 0.88f, 0f);
            }

            if (isAiming)
            {
                RightArmPivot.localRotation = Quaternion.Euler(-88f, -4f, 0f);
                TorsoPivot.localRotation = Quaternion.Euler(0f, 12f, 0f);
            }
            else if (_attackTimer > 0f)
            {
                float t = Mathf.Sin((_attackTimer / 0.26f) * Mathf.PI);
                if (_attackCombo == 0)
                {
                    RightArmPivot.localRotation = Quaternion.Euler(-105f * t, -15f * t, 0f);
                    TorsoPivot.localRotation = Quaternion.Euler(0f, -22f * t, 0f);
                }
                else if (_attackCombo == 1)
                {
                    LeftArmPivot.localRotation = Quaternion.Euler(-105f * t, 15f * t, 0f);
                    TorsoPivot.localRotation = Quaternion.Euler(0f, 22f * t, 0f);
                }
                else
                {
                    // Finishing kick!
                    RightLegPivot.localRotation = Quaternion.Euler(-95f * t, 0f, 0f);
                    TorsoPivot.localRotation = Quaternion.Euler(-12f * t, -18f * t, 0f);
                }
            }
            else
            {
                TorsoPivot.localRotation = Quaternion.Lerp(TorsoPivot.localRotation, Quaternion.identity, dt * 12f);
            }
        }
    }
}
