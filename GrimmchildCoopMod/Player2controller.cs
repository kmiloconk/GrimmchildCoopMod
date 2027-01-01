using GrimmchildCoop;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using System.Collections;
using UnityEngine;



namespace GrimmchildCoopMod
{
    public class Player2Controller : MonoBehaviour
    {
        private const float MoveSpeed = 8f;
        private const float AttackCooldown = 0.6f;


        private const float TeleportDistance = 15f;

        private bool resting;
        private bool previousBenchState;
        private bool receivingHit;

        private Rigidbody2D body;
        private PlayMakerFSM controlFSM;
        private tk2dSpriteAnimator animator;
        private float teleportTimer;
        private bool animatorWasEnabled;
        private bool controlFsmWasEnabled;

        private bool handlingKnightRespawn;

        private bool respawnSleeping;

        private float attackCooldownTimer;
        private bool teleporting;
        private bool dead;
        private bool reviving;
        private bool sceneResetComplete = true;

        private MeshRenderer[] meshRenderers;
        private Collider2D[] grimmColliders;
        private const float HitStopDuration = 0.08f;

        private const float HitInvulnerabilityDuration = 0.75f;

        private int currentHealth;
        private int maxHealth;
        private bool invulnerableAfterHit;
        private bool deathSequenceComplete;

        
        
        private const float ShortTeleportCooldown = 1.5f;

        private const float ShortDodgeOutTime = 0.16f;
        private const float ShortDodgeInvisibleTime = 0.30f;
        private const float ShortDodgeInTime = 0.16f;

        private float shortTeleportCooldownTimer;
        private bool previousShortTeleportPressed;
        private InControl.InputDevice shortTeleportDevice;

        private bool shortDodgeActive;
        private bool shortDodgeInvisible;
        private Coroutine shortDodgeCoroutine;

       

        public bool IsDodging
        {
            get { return shortDodgeActive; }
        }

        public bool IsDead
        {
            get { return dead; }
        }

        public bool CanTargetEnemies
        {
            get
            {
                return isActiveAndEnabled &&
                       sceneResetComplete &&
                       !dead &&
                       !reviving &&
                       !resting &&
                       !respawnSleeping &&
                       !handlingKnightRespawn &&
                       !receivingHit;
            }
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            controlFSM = GrimmSprite.GetControlFSM(gameObject);
            animator = GetComponent<tk2dSpriteAnimator>();

            CreateHurtbox();

            if (GetComponent<GrimmchildGeoCollector>() == null)
            {
                gameObject.AddComponent<GrimmchildGeoCollector>();
            }

            if (GetComponent<GrimmchildTargeting>() == null)
            {
                gameObject.AddComponent<GrimmchildTargeting>();
            }

            meshRenderers =
                GetComponentsInChildren<MeshRenderer>(true);

            grimmColliders =
                GetComponentsInChildren<Collider2D>(true);

            dead = GrimmchildCoopMod.GrimmchildIsDead;

            deathSequenceComplete = dead;

            maxHealth = GrimmchildHUD.GetGrimmchildMaxHealth();

            if (GrimmchildCoopMod.GrimmchildCurrentHealth < 0)
            {
                GrimmchildCoopMod.GrimmchildCurrentHealth =
                    dead ? 0 : maxHealth;
            }

            currentHealth =
                Mathf.Clamp(
                    GrimmchildCoopMod.GrimmchildCurrentHealth,
                    0,
                    maxHealth);

            GrimmchildHUD.SetHealth(currentHealth);

            if (dead)
            {
                ApplyDeadStateImmediately();
            }

            if (body == null)
            {
                Modding.Logger.LogError(
                    "[GrimmchildCoopMod] Grimmchild no tiene Rigidbody2D.");
            }

            if (controlFSM == null)
            {
                Modding.Logger.LogError(
                    "[GrimmchildCoopMod] No se encontró la FSM Control.");
            }

            if (animator == null)
            {
                Modding.Logger.LogError(
                    "[GrimmchildCoopMod] No se encontró tk2dSpriteAnimator.");
            }
        }

        private void Update()
        {
            
            InputManager.UpdateAttackState();

            if (!sceneResetComplete)
                return;

            UpdateBenchState();

            UpdateMaxHealth();

            UpdateShortTeleport();

            if (dead && deathSequenceComplete && !reviving)
            {
                SetGrimmchildVisible(false);
                StopDeadIdleAudio();
            }


            if (dead ||reviving ||resting ||receivingHit || shortDodgeActive)
            {
                return;
            }

            UpdateAttack();
            UpdateTeleport();
        }

        private void FixedUpdate()
        {
            if (dead ||
                reviving ||
                resting ||
                receivingHit)
            {
                return;
            }

            if (shortDodgeActive &&
                !shortDodgeInvisible)
            {
                if (body != null)
                {
                    body.velocity = Vector2.zero;
                }

                return;
            }

            UpdateMovement();
        }

        private void UpdateMovement()
        {
            if (body == null ||
                teleporting ||
                receivingHit ||
                resting)
            {
                return;
            }

            Vector2 input = InputManager.GetMovement();

            body.velocity = input * MoveSpeed;

            if (Mathf.Abs(input.x) > 0.05f)
            {
                UpdateFacing(input.x);
            }

            if (!shortDodgeActive)
            {
                UpdateFlyingAnimation();
            }
        }

        private void UpdateBenchState()
        {
            bool currentlyAtBench = IsKnightResting();

            
            if (respawnSleeping)
            {
                if (!currentlyAtBench &&
                    previousBenchState)
                {
                    StartCoroutine(
                        WakeFromRespawnRoutine());
                }

                previousBenchState =
                    currentlyAtBench;

                return;
            }

            if (GrimmchildCoopMod.ReviveAfterKnightDeathPending)
            {
                previousBenchState =
                    currentlyAtBench;

                return;
            }

            if (currentlyAtBench &&
                !previousBenchState)
            {
                if (dead && !reviving)
                {
                    StartCoroutine(
                        ReviveRoutine());
                }
                else if (!dead)
                {
                    StartResting();
                }
            }
            else if (!currentlyAtBench &&
                     previousBenchState &&
                     resting)
            {
                StopResting();
            }

            previousBenchState =
                currentlyAtBench;
        }

        private bool IsKnightResting()
        {
            if (PlayerData.instance == null)
                return false;

            return PlayerData.instance.GetBool("atBench");
        }

        private void StartResting()
        {
            if (resting || controlFSM == null)
                return;

            StopAllCoroutines();

            if (shortDodgeActive)
            {
                CancelShortDodge();
            }

            teleporting = false;
            resting = true;

            RestoreFullHealth();

            if (body != null)
            {
                body.velocity = Vector2.zero;
            }


            controlFSM.SetState("Rest Start");


            if (animator != null)
            {
                animator.Play("Fly 4");
            }
        }

        private void StopResting()
        {
            if (!resting || controlFSM == null)
                return;

            StartCoroutine(WakeUpRoutine());
        }

        private IEnumerator WaitForWake()
        {
            float timeout = 3f;

            while (controlFSM != null && timeout > 0f)
            {
                if (controlFSM.ActiveStateName == "Follow")
                    break;

                timeout -= UnityEngine.Time.deltaTime;
                yield return null;
            }

            yield return null;
            yield return null;

            resting = false;

            if (animator != null && !animator.IsPlaying("Fly 4"))
                animator.Play("Fly 4");

            RestartFlyingAudio();

        }

        private void UpdateMaxHealth()
        {
            int newMaxHealth =
                GrimmchildHUD.GetGrimmchildMaxHealth();

            if (newMaxHealth == maxHealth)
                return;

            int difference =
                newMaxHealth - maxHealth;

            maxHealth =
                newMaxHealth;

            /*
             * If the Knight gained a permanent mask,
             * Grimmchild also gains the new HP immediately.
             */
            if (difference > 0 && !dead)
            {
                currentHealth += difference;
            }

            currentHealth =
                Mathf.Clamp(
                    currentHealth,
                    0,
                    maxHealth);

            GrimmchildHUD.SetHealth(
                currentHealth);

            Modding.Logger.Log(
                "[GrimmchildCoopMod] Grimmchild Max HP changed: " +
                maxHealth);
        }
        public void HandleKnightRespawn()
        {
            if (handlingKnightRespawn ||
                dead ||
                reviving)
            {
                return;
            }

            StartCoroutine(
                HandleKnightRespawnRoutine());
        }

        private IEnumerator HandleKnightRespawnRoutine()
        {
            handlingKnightRespawn = true;

            /*
             * Esperamos a que el Caballero haya reaparecido
             * realmente sentado en la banca.
             */
            while (HeroController.instance == null ||
                   PlayerData.instance == null ||
                   !PlayerData.instance.GetBool("atBench"))
            {
                yield return null;
            }

            /*
             * Damos dos frames para que el juego termine
             * de posicionar al Caballero.
             */
            yield return null;
            yield return null;

            EnterKnightRespawnSleep();

            handlingKnightRespawn = false;

            GrimmchildCoopMod.CompleteKnightRespawn();

            Modding.Logger.Log(
                "[GrimmchildCoopMod] Respawn del Caballero completado con Grimmchild dormido.");
        }

        private void ApplyDeadStateImmediately()
        {
            dead = true;
            deathSequenceComplete = true;
            reviving = false;
            resting = false;
            teleporting = false;

            StopAllGrimmchildAudio();
            SetGrimmchildVisible(false);

            if (body != null)
            {
                body.velocity = Vector2.zero;
                body.simulated = false;
            }
        }

        private void RestartFlyingAudio()
        {
            UnityEngine.AudioSource[] audioSources =
                GetComponentsInChildren<UnityEngine.AudioSource>(true);

            foreach (UnityEngine.AudioSource source in audioSources)
            {
                if (source == null || source.clip == null)
                    continue;

                if (source.clip.name != "grimmchild_fly_loop")
                    continue;

                source.enabled = true;
                source.loop = true;


                source.Stop();
                source.time = 0f;
                source.Play();


                return;
            }

            Modding.Logger.Log(
                "[GrimmchildCoopMod] No se encontró grimmchild_fly_loop.");
        }

        private void UpdateFlyingAnimation()
        {
            if (animator == null || teleporting || IsAttacking())
                return;

            if (!animator.IsPlaying("Fly 4"))
            {
                animator.Play("Fly 4");
            }
        }

        private void UpdateFacing(float horizontal)
        {
            Vector3 scale = transform.localScale;
            float absoluteX = Mathf.Abs(scale.x);

            scale.x = horizontal > 0f
                ? absoluteX
                : -absoluteX;

            transform.localScale = scale;
        }

        private void UpdateAttack()
        {
            if (attackCooldownTimer > 0f)
            {
                attackCooldownTimer -= Time.deltaTime;
            }

            if (!InputManager.AttackWasPressed())
                return;

            if (attackCooldownTimer > 0f)
                return;

            if (StartAttack())
            {
                attackCooldownTimer = AttackCooldown;
            }
        }

        private bool ConfigureSelectedTargetForAttack()
        {
            if (controlFSM == null ||
                controlFSM.Fsm == null)
            {
                return false;
            }

            FsmState checkState =
                controlFSM.Fsm.GetState("Check For Target");

            if (checkState == null ||
                checkState.Actions == null)
            {
                return false;
            }

            // Get the target selected by Player 2.
            GrimmchildTargeting targeting =
                GetComponent<GrimmchildTargeting>();

            HealthManager selected =
                targeting != null
                    ? targeting.CurrentTarget
                    : null;

            bool hasSelectedTarget =
                selected != null &&
                selected.isActiveAndEnabled &&
                selected.gameObject.activeInHierarchy &&
                selected.hp > 0;

            // Find the original FSM Target variable.
            FsmGameObject targetVariable = null;

            if (controlFSM.Fsm.Variables != null &&
                controlFSM.Fsm.Variables.GameObjectVariables != null)
            {
                foreach (FsmGameObject variable in
                         controlFSM.Fsm.Variables.GameObjectVariables)
                {
                    if (variable != null &&
                        variable.Name == "Target")
                    {
                        targetVariable = variable;
                        break;
                    }
                }
            }

            if (targetVariable == null)
            {
                Modding.Logger.LogError(
                    "[GrimmchildCoopMod] Attack Target variable not found.");

                return false;
            }

            // Find the vanilla automatic target search action.
            CallMethodProper vanillaSearch = null;

            foreach (FsmStateAction action in checkState.Actions)
            {
                CallMethodProper call =
                    action as CallMethodProper;

                if (call == null ||
                    call.methodName == null ||
                    call.behaviour == null)
                {
                    continue;
                }

                if (call.methodName.Value == "GetTarget" &&
                    call.behaviour.Value == "GrimmEnemyRange")
                {
                    vanillaSearch = call;
                    break;
                }
            }

            if (vanillaSearch == null)
            {
                Modding.Logger.LogError(
                    "[GrimmchildCoopMod] Vanilla target search action not found.");

                return false;
            }

            if (hasSelectedTarget)
            {
                /*
                 * The player selected a target.
                 * Prevent the vanilla search from replacing it.
                 */
                vanillaSearch.Enabled = false;

                targetVariable.Value =
                    selected.gameObject;

                
            }
            else
            {
                /*
                 * No selected target.
                 * Restore the original automatic targeting.
                 */
                vanillaSearch.Enabled = true;

                targetVariable.Value = null;
            }

            return true;
        }
        private bool StartAttack()
        {
            if (controlFSM == null || IsAttacking())
                return false;

            if (!ConfigureSelectedTargetForAttack())
                return false;

            UpdateGrimmchildDamage();

            controlFSM.SetState("Check For Target");

            return true;
        }


        private bool IsAttacking()
        {
            if (controlFSM == null)
                return false;

            string state = controlFSM.ActiveStateName;

            return state == "Check For Target" ||
                   state == "Antic" ||
                   state == "Shoot";
        }

        private void UpdateShortTeleport()
        {
            // Update cooldown.
            if (shortTeleportCooldownTimer > 0f)
            {
                shortTeleportCooldownTimer =
                    Mathf.Max(
                        0f,
                        shortTeleportCooldownTimer - Time.deltaTime);
            }

            InControl.InputDevice device =
                InputManager.GetPlayer2Device();

            bool currentlyPressed =
                device != null &&
                device.RightTrigger.IsPressed;

            // Prevent accidental activation when controllers change.
            if (!object.ReferenceEquals(
                shortTeleportDevice,
                device))
            {
                shortTeleportDevice = device;
                previousShortTeleportPressed = currentlyPressed;
                return;
            }

            bool pressedThisFrame =
                currentlyPressed &&
                !previousShortTeleportPressed;

            previousShortTeleportPressed = currentlyPressed;

            if (!pressedThisFrame)
                return;

            if (shortTeleportCooldownTimer > 0f)
                return;

            // Grimmchild must be available for gameplay.
            if (dead ||
                reviving ||
                resting ||
                respawnSleeping ||
                receivingHit ||
                teleporting ||
                body == null ||
                !body.simulated)
            {
                return;
            }

            if (GameManager.instance == null ||
                !GameManager.instance.IsGameplayScene() ||
                Time.timeScale <= 0f)
            {
                return;
            }

            // Avoid interfering with the original attack sequence.
            if (IsAttacking())
                return;

            if (TryShortTeleport())
            {
                shortTeleportCooldownTimer =
                    ShortTeleportCooldown;
            }
        }

        private bool TryShortTeleport()
        {
            if (shortDodgeActive ||
                body == null ||
                animator == null ||
                controlFSM == null)
            {
                return false;
            }

            // The FSM must be running.
            if (!controlFSM.enabled)
            {

                return false;
            }

            /*
             * Do not require the Follow state.
             * Damage can temporarily change the FSM state.
             */
            shortDodgeCoroutine =
                StartCoroutine(ShortDodgeRoutine());

            return true;
        }

        private IEnumerator ShortDodgeRoutine()
        {
            shortDodgeActive = true;

            body.velocity = Vector2.zero;

            
            controlFSM.enabled = false;

            animator.enabled = true;

            // Original disappearance animation.
            PlayVanillaTeleportSound("Tele Start");
            animator.Play("Tele Out 4");

            yield return new WaitForSeconds(
                ShortDodgeOutTime);

            // Hide the sprite without disabling colliders.
            SetShortDodgeSpriteVisible(false);

            PlayVanillaTeleportBurst("Burst Out");

            shortDodgeInvisible = true;

            yield return new WaitForSeconds(
                ShortDodgeInvisibleTime);

            shortDodgeInvisible = false;

            body.velocity = Vector2.zero;

            // Original black burst at the new position.
            PlayVanillaTeleportBurst("Spawn");

            // Original reappearance animation.
            SetShortDodgeSpriteVisible(true);

            PlayVanillaTeleportSound("Spawn");

            animator.Play("Tele In 4");

            yield return new WaitForSeconds(
                ShortDodgeInTime);

            FinishShortDodge();
        }

        private void SetShortDodgeSpriteVisible(bool visible)
        {
            if (meshRenderers == null)
                return;

            foreach (MeshRenderer renderer in meshRenderers)
            {
                if (renderer == null)
                    continue;

                /*
                 * Do not hide the original teleport effects.
                 */
                bool isTeleportEffect = false;

                Transform current = renderer.transform;

                while (current != null &&
                       current != transform)
                {
                    if (current.name == "Burst" ||
                        current.name == "Burst 2")
                    {
                        isTeleportEffect = true;
                        break;
                    }

                    current = current.parent;
                }

                if (isTeleportEffect)
                    continue;

                renderer.enabled = visible;
            }
        }

        private void FinishShortDodge()
        {
            
            if (!shortDodgeActive)
                return;

            shortDodgeInvisible = false;
            shortDodgeActive = false;
            shortDodgeCoroutine = null;

            SetShortDodgeSpriteVisible(true);

            if (body != null)
            {
                body.velocity = Vector2.zero;
            }

            if (controlFSM != null)
            {
                controlFSM.enabled = true;

                if (!dead && !resting && !reviving)
                {
                    controlFSM.SetState("Follow");
                }
            }

            if (animator != null &&
                !dead &&
                !resting &&
                !reviving)
            {
                animator.Play("Fly 4");
            }

            GrimmchildHurtbox hurtbox =
                GetComponentInChildren<GrimmchildHurtbox>(true);

            if (hurtbox != null)
            {
                hurtbox.ResetHit();
            }
        }

        private void CancelShortDodge()
        {
            if (shortDodgeCoroutine != null)
            {
                StopCoroutine(shortDodgeCoroutine);
                shortDodgeCoroutine = null;
            }

            FinishShortDodge();
        }

        private void UpdateTeleport()
        {
            if (controlFSM == null ||
                HeroController.instance == null)
            {
                return;
            }

            if (teleporting)
            {
                teleportTimer += Time.deltaTime;

                if (teleportTimer < 4f)
                    return;



                StopAllCoroutines();

                teleporting = false;
                teleportTimer = 0f;

                controlFSM.SetState("Follow");

                if (animator != null)
                {
                    animator.Play("Fly 4");
                }
            }

            if (IsAttacking())
                return;

            float distance = Vector2.Distance(
                transform.position,
                HeroController.instance.transform.position
            );

            if (distance >= TeleportDistance)
            {
                StartCoroutine(OriginalTeleportRoutine());
            }
        }

        private IEnumerator OriginalTeleportRoutine()
        {
            teleporting = true;

            if (body != null)
            {
                body.velocity = Vector2.zero;
            }



            if (controlFSM == null)
            {
                teleporting = false;
                yield break;
            }

            controlFSM.SetState("Tele Start");

            float timeout = 3f;

            yield return null;

            while (timeout > 0f)
            {
                if (controlFSM == null)
                    break;

                if (controlFSM.ActiveStateName == "Follow")
                    break;

                timeout -= Time.deltaTime;
                yield return null;
            }

            if (controlFSM != null &&
                controlFSM.ActiveStateName != "Follow")
            {


                controlFSM.SetState("Follow");
            }

            teleporting = false;

            if (animator != null)
            {
                animator.Play("Fly 4");
            }
        }

        private void OnDisable()
        {
            StopAllCoroutines();

            if (shortDodgeActive && !dead)
            {
                SetShortDodgeSpriteVisible(true);
            }

            shortDodgeInvisible = false;
            shortDodgeActive = false;
            shortDodgeCoroutine = null;

            if (animator != null)
            {
                animator.enabled = true;
            }

            if (controlFSM != null)
            {
                controlFSM.enabled = true;
            }

            teleporting = false;
            teleportTimer = 0f;
            attackCooldownTimer = 0f;

            shortTeleportCooldownTimer = 0f;
            previousShortTeleportPressed = false;
            shortTeleportDevice = null;

            reviving = false;
            resting = false;
            receivingHit = false;
            respawnSleeping = false;
            handlingKnightRespawn = false;
            invulnerableAfterHit = false;
            previousBenchState = false;

            if (body != null)
            {
                body.velocity = Vector2.zero;
            }
        }

        private void OnEnable()
        {
            sceneResetComplete = false;
            StartCoroutine(ResetAfterSceneChange());
        }

        private IEnumerator ResetAfterSceneChange()
        {
            sceneResetComplete = false;

            yield return null;
            yield return null;

            body = GetComponent<Rigidbody2D>();
            controlFSM = GrimmSprite.GetControlFSM(gameObject);
            animator = GetComponent<tk2dSpriteAnimator>();

            resting = false;
            receivingHit = false;
            reviving = false;
            previousBenchState = false;
            respawnSleeping = false;
            handlingKnightRespawn = false;
            invulnerableAfterHit = false;

            if (animator != null)
            {
                animator.enabled = true;
            }

            if (controlFSM != null)
            {
                controlFSM.enabled = true;
            }

            teleporting = false;
            teleportTimer = 0f;
            attackCooldownTimer = 0f;

            dead = GrimmchildCoopMod.GrimmchildIsDead;

            if (dead)
            {
                ApplyDeadStateImmediately();

                sceneResetComplete = true;

                Modding.Logger.Log(
                    "[GrimmchildCoopMod] Grimmchild continúa muerto tras cambiar de escena.");

                yield break;
            }

            SetGrimmchildVisible(true);

            if (body != null)
            {
                body.simulated = true;
                body.velocity = Vector2.zero;
            }

            RestoreControlState();

            RestartFlyingAudio();

            sceneResetComplete = true;

            Modding.Logger.LogDebug(
                "[GrimmchildCoopMod] Grimmchild reiniciado después del cambio de escena.");
        }

        private IEnumerator WakeUpRoutine()
        {
            float waitForSleepTimeout = 1f;


            while (controlFSM != null &&
                   controlFSM.ActiveStateName != "Rest Start" &&
                   waitForSleepTimeout > 0f)
            {
                waitForSleepTimeout -= Time.deltaTime;
                yield return null;
            }

            if (controlFSM == null)
            {
                resting = false;
                yield break;
            }

            if (controlFSM.ActiveStateName == "Rest Start")
            {

                controlFSM.SendEvent("BENCHREST END");
            }
            else
            {

                controlFSM.SetState("Wake");
            }

            yield return StartCoroutine(WaitForWake());
        }

        private void UpdateGrimmchildDamage()
        {
            if (controlFSM == null)
                return;

            FsmState shootState = controlFSM.Fsm.GetState("Shoot");

            if (shootState == null)
            {
                Modding.Logger.Log(
                    "[GrimmchildCoopMod] No se encontró el estado Shoot.");

                return;
            }

            foreach (FsmStateAction action in shootState.Actions)
            {
                SetFsmInt setFsmInt = action as SetFsmInt;

                if (setFsmInt == null)
                    continue;

                string fsmName = setFsmInt.fsmName != null
                    ? setFsmInt.fsmName.Value
                    : string.Empty;

                string variableName = setFsmInt.variableName != null
                    ? setFsmInt.variableName.Value
                    : string.Empty;

                if (fsmName != "Attack" ||
                    variableName != "Damage")
                {
                    continue;
                }

                int damage = 11;

                if (GrimmchildCoopMod.Settings.ScaleDamageWithNail)
                {
                    damage = GetKnightNailDamage();
                }

                if (damage <= 0)
                    damage = 11;

                setFsmInt.setValue.Value = damage;

                Modding.Logger.LogDebug(
                    "[GrimmchildCoopMod] Daño de Grimmchild configurado: " +
                    damage);

                return;
            }

            Modding.Logger.Log(
                "[GrimmchildCoopMod] No se encontró la acción de daño en Shoot.");
        }

        private int GetKnightNailDamage()
        {
            if (PlayerData.instance == null)
                return 5;

            int nailDamage =
                PlayerData.instance.GetInt("nailDamage");

            return nailDamage > 0
                ? nailDamage
                : 5;
        }

        private void CreateHurtbox()
        {
            Transform existing =
                transform.Find("Player2 Hurtbox");

            if (existing != null)
                return;

            GameObject hurtboxObject =
                new GameObject("Player2 Hurtbox");

            hurtboxObject.transform.SetParent(transform);
            hurtboxObject.transform.localPosition = Vector3.zero;
            hurtboxObject.transform.localRotation = Quaternion.identity;
            hurtboxObject.transform.localScale = Vector3.one;

            /*
             * Usamos la misma capa que HeroBox para que ataques,
             * proyectiles y peligros interactúen con esta hurtbox
             * igual que con el Caballero.
             */
            hurtboxObject.layer = GetHeroDamageLayer();

            CircleCollider2D hurtbox =
                hurtboxObject.AddComponent<CircleCollider2D>();

            hurtbox.isTrigger = true;
            hurtbox.radius = 0.65f;

            hurtboxObject.AddComponent<GrimmchildHurtbox>();

            Modding.Logger.Log(
                "[GrimmchildCoopMod] Hurtbox creada en capa: " +
                LayerMask.LayerToName(hurtboxObject.layer));
        }

        public void ReviveAfterKnightDeath()
        {
            if (!dead || reviving)
                return;

            StartCoroutine(
                ReviveAfterKnightDeathRoutine());
        }

        private IEnumerator ReviveAfterKnightDeathRoutine()
        {
            reviving = true;

            Modding.Logger.Log(
                "[GrimmchildCoopMod] Esperando respawn del Caballero con Grimmchild muerto...");

            while (!sceneResetComplete)
            {
                yield return null;
            }

            while (HeroController.instance == null ||
                   PlayerData.instance == null ||
                   !PlayerData.instance.GetBool("atBench"))
            {
                yield return null;
            }

            yield return null;
            yield return null;

            /*
             * Revivimos lógicamente a Grimmchild.
             */
            dead = false;
            reviving = false;
            deathSequenceComplete = false;

            GrimmchildCoopMod.SetGrimmchildDead(false);

            RestoreFullHealth();

            EnterKnightRespawnSleep();

            GrimmchildHurtbox hurtbox =
                GetComponentInChildren<GrimmchildHurtbox>(true);

            if (hurtbox != null)
            {
                hurtbox.ResetHit();
            }

            /*
             * MUY IMPORTANTE:
             * hay dos flags pendientes cuando mueren ambos.
             * Tenemos que limpiar LAS DOS para que no se
             * ejecute HandleKnightRespawn después.
             */
            GrimmchildCoopMod.CompleteKnightDeathRevive();
            GrimmchildCoopMod.CompleteKnightRespawn();

            Modding.Logger.Log(
                "[GrimmchildCoopMod] Grimmchild revivido directamente dormido junto al Caballero.");
        }

        private Vector3 GetKnightRespawnSleepPosition()
        {
            if (HeroController.instance == null)
                return transform.position;

            Vector3 heroPosition =
                HeroController.instance.transform.position;

            /*
             * Buscamos suelo un poco al lado del Caballero.
             */
            float targetX =
                heroPosition.x + 1.25f;

            Vector2 rayOrigin =
                new Vector2(
                    targetX,
                    heroPosition.y + 2f);

            RaycastHit2D[] hits =
                Physics2D.RaycastAll(
                    rayOrigin,
                    Vector2.down,
                    6f);

            foreach (RaycastHit2D hit in hits)
            {
                if (hit.collider == null)
                    continue;

                if (hit.collider.isTrigger)
                    continue;

                /*
                 * Ignoramos colliders de Grimmchild.
                 */
                if (hit.collider.transform == transform ||
                    hit.collider.transform.IsChildOf(transform))
                {
                    continue;
                }

                /*
                 * Ignoramos colliders del Caballero.
                 */
                if (HeroController.instance != null &&
                    (hit.collider.transform ==
                        HeroController.instance.transform ||
                     hit.collider.transform.IsChildOf(
                        HeroController.instance.transform)))
                {
                    continue;
                }

                /*
                 * Ponemos el centro de Grimmchild ligeramente
                 * por encima del punto del suelo.
                 */
                return new Vector3(
                    targetX,
                    hit.point.y + 0.45f,
                    transform.position.z);
            }

            /*
             * Fallback por si no encontramos suelo.
             */
            return new Vector3(
                heroPosition.x + 1.25f,
                heroPosition.y - 0.8f,
                transform.position.z);
        }


        private void EnterKnightRespawnSleep()
        {
            if (HeroController.instance == null)
                return;

            Vector3 sleepPosition =
                GetKnightRespawnSleepPosition();

            transform.position =
                sleepPosition;

            if (body != null)
            {
                body.simulated = true;
                body.velocity = Vector2.zero;
                body.position = sleepPosition;
            }

            SetGrimmchildVisible(true);

            teleporting = false;
            teleportTimer = 0f;
            attackCooldownTimer = 0f;
            receivingHit = false;

            resting = true;
            respawnSleeping = true;
            previousBenchState = true;

            /*
             * NO Rest Start.
             * NO Fly 4.
             * NO Tele.
             *
             * Aparece directamente en el estado
             * de estar dormido.
             */
            if (controlFSM != null)
            {
                controlFSM.enabled = true;
                controlFSM.SetState("Rest Pause");
            }

            if (animator != null)
            {
                animator.enabled = true;
            }

            StopFlyingAudio();

            Modding.Logger.Log(
                "[GrimmchildCoopMod] Grimmchild colocado dormido después del respawn.");
        }

        private IEnumerator WakeFromRespawnRoutine()
        {
            if (!respawnSleeping)
                yield break;

            respawnSleeping = false;

            /*
             * Ya está dormido en Rest Pause.
             * No necesitamos esperar a Rest Start como hace
             * WakeUpRoutine().
             */
            if (controlFSM != null)
            {
                controlFSM.enabled = true;
                controlFSM.SetState("Wake");
            }

            yield return StartCoroutine(
                WaitForWake());
        }

        private int GetHeroDamageLayer()
        {
            if (HeroController.instance == null)
                return gameObject.layer;

            Collider2D[] heroColliders =
                HeroController.instance.GetComponentsInChildren<Collider2D>(true);

            foreach (Collider2D collider in heroColliders)
            {
                if (collider != null &&
                    collider.gameObject.name == "HeroBox")
                {
                    return collider.gameObject.layer;
                }
            }

            return HeroController.instance.gameObject.layer;
        }
        public void Kill()
        {
            if (dead ||
                reviving ||
                receivingHit ||
                invulnerableAfterHit ||
                shortDodgeActive)
            {
                return;
            }

            StartCoroutine(HitRoutine());
        }

        private IEnumerator HitRoutine()
        {
            receivingHit = true;

            if (body != null)
            {
                body.velocity = Vector2.zero;
            }

            PlayHitFlash();
            PlayHitVibration();

            if (animator != null)
            {
                animatorWasEnabled = animator.enabled;
                animator.enabled = false;
            }

            if (controlFSM != null)
            {
                controlFsmWasEnabled = controlFSM.enabled;
                controlFSM.enabled = false;
            }

            yield return new WaitForSecondsRealtime(
                HitStopDuration);

            if (animator != null)
            {
                animator.enabled =
                    animatorWasEnabled;
            }

            if (controlFSM != null)
            {
                controlFSM.enabled =
                    controlFsmWasEnabled;
            }

            receivingHit = false;

            currentHealth--;

            if (currentHealth < 0)
            {
                currentHealth = 0;
            }

            GrimmchildCoopMod.GrimmchildCurrentHealth = currentHealth;

            GrimmchildHUD.SetHealth(currentHealth);

            Modding.Logger.Log(
                "[GrimmchildCoopMod] Grimmchild HP: " +
                currentHealth +
                "/" +
                maxHealth);

            if (currentHealth <= 0)
            {
                dead = true;
                resting = false;
                teleporting = false;
                teleportTimer = 0f;
                attackCooldownTimer = 0f;

                GrimmchildCoopMod.SetGrimmchildDead(true);

                StartCoroutine(
                    DeathRoutine());

                yield break;
            }

            /*
             * Grimmchild survived.
             * Give him a short invulnerability period so that
             * OnTriggerStay/OnCollisionStay cannot drain all HP
             * from a single contact.
             */
            invulnerableAfterHit = true;

            GrimmchildHurtbox hurtbox =
                GetComponentInChildren<GrimmchildHurtbox>(true);

            if (hurtbox != null)
            {
                hurtbox.ResetHit();
            }

            yield return new WaitForSecondsRealtime(
                HitInvulnerabilityDuration);

            invulnerableAfterHit = false;

            if (hurtbox != null)
            {
                hurtbox.ResetHit();
            }
        }


        private IEnumerator DeathRoutine()
        {
            Modding.Logger.Log(
                "[GrimmchildCoopMod] Grimmchild ha muerto.");

            deathSequenceComplete = false;

            if (body != null)
            {
                body.velocity = Vector2.zero;
            }

            /*
             * Use Grimmchild's original despawn sequence.
             *
             * Despawn:
             * - Tele Out 4
             * - Stops the normal audio
             * - Plays the original despawn sound
             *
             * Then the FSM automatically continues to Burst Out 2,
             * which handles the final disappearance effect.
             */
            if (controlFSM != null)
            {
                controlFSM.enabled = true;
                controlFSM.SetState("Despawn");

                /*
                 * Wait until the vanilla despawn sequence has passed
                 * through Despawn and Burst Out 2.
                 */
                float timeout = 2f;

                yield return null;

                while (timeout > 0f)
                {
                    if (controlFSM == null)
                        break;

                    string state = controlFSM.ActiveStateName;

                    if (state != "Despawn" &&
                        state != "Burst Out 2")
                    {
                        break;
                    }

                    timeout -= Time.deltaTime;
                    yield return null;
                }
            }
            else if (animator != null)
            {
                /*
                 * Fallback in case the Control FSM is unavailable.
                 */
                animator.Play("Tele Out 4");

                yield return new WaitForSeconds(0.25f);
            }

            /*
             * From this point Grimmchild is completely dead.
             * Our code only keeps the dead state stable.
             */
            SetGrimmchildVisible(false);

            StopAllGrimmchildAudio();

            if (body != null)
            {
                body.velocity = Vector2.zero;
                body.simulated = false;
            }

            deathSequenceComplete = true;

            Modding.Logger.Log(
                "[GrimmchildCoopMod] Grimmchild oculto hasta descansar en una banca.");
        }

        private void PlayHitFlash()
        {
            SpriteFlash[] flashes = GetComponents<SpriteFlash>();

            foreach (SpriteFlash flash in flashes)
            {
                if (flash != null)
                {
                    flash.FlashGrimmHit();
                }
            }
        }
        private IEnumerator ReviveRoutine()
        {
            if (!dead || reviving)
                yield break;

            reviving = true;

            Modding.Logger.Log(
                "[GrimmchildCoopMod] Reviviendo a Grimmchild en la banca.");

            if (HeroController.instance != null)
            {
                transform.position =
                    HeroController.instance.transform.position;
            }

            if (body != null)
            {
                body.simulated = true;
                body.velocity = Vector2.zero;
                body.position = transform.position;
            }

            SetGrimmchildVisible(true);

            /*
             * Tele reproduce el sonido original de aparición y
             * vuelve a habilitar el renderer.
             */
            if (controlFSM != null)
            {
                controlFSM.SetState("Tele");
            }
            else if (animator != null)
            {
                animator.Play("Tele In 4");
            }

            yield return new WaitForSeconds(0.3f);

            dead = false;
            reviving = false;
            resting = true;
            deathSequenceComplete = false;

            GrimmchildCoopMod.SetGrimmchildDead(false);

            RestoreFullHealth();

            if (controlFSM != null)
            {
                controlFSM.SetState("Rest Pause");
            }

            GrimmchildHurtbox hurtbox = GetComponentInChildren<GrimmchildHurtbox>(true);

            if (hurtbox != null)
            {
                hurtbox.ResetHit();
            }

            RestartFlyingAudio();

            Modding.Logger.Log(
                "[GrimmchildCoopMod] Grimmchild revivido.");
        }

        private void SetGrimmchildVisible(bool visible)
        {
            if (meshRenderers != null)
            {
                foreach (MeshRenderer renderer in meshRenderers)
                {
                    if (renderer != null)
                    {
                        renderer.enabled = visible;
                    }
                }
            }

            if (grimmColliders != null)
            {
                foreach (Collider2D collider in grimmColliders)
                {
                    if (collider != null)
                    {
                        collider.enabled = visible;
                    }
                }
            }
        }

        private void StopFlyingAudio()
        {
            AudioSource[] audioSources =
                GetComponentsInChildren<AudioSource>(true);

            foreach (AudioSource source in audioSources)
            {
                if (source == null || source.clip == null)
                    continue;

                if (source.clip.name != "grimmchild_fly_loop")
                    continue;

                source.Stop();
                return;
            }
        }

        private void StopAllGrimmchildAudio()
        {
            AudioSource[] audioSources =
                GetComponentsInChildren<AudioSource>(true);

            foreach (AudioSource source in audioSources)
            {
                if (source == null)
                    continue;

                source.Stop();
            }
        }

        private void StopDeadIdleAudio()
        {
            if (!dead || !deathSequenceComplete)
                return;

            AudioSource[] audioSources =
                GetComponentsInChildren<AudioSource>(true);

            foreach (AudioSource source in audioSources)
            {
                if (source == null ||
                    source.clip == null)
                {
                    continue;
                }

                if (source.clip.name == "Grimmbat_idle" &&
                    source.isPlaying)
                {
                    source.Stop();
                }
            }
        }

        private void PlayHitVibration()
        {
            InControl.InputDevice device =
                InputManager.GetPlayer2Device();

            if (device == null)
                return;

            StartCoroutine(HitVibrationRoutine(device));
        }

        private IEnumerator HitVibrationRoutine(
            InControl.InputDevice device)
        {
            device.Vibrate(0.7f, 0.9f);

            yield return new WaitForSecondsRealtime(0.12f);

            device.StopVibration();
        }

        private void RestoreControlState()
        {
            if (controlFSM != null)
            {
                controlFSM.enabled = true;

                if (!dead)
                {
                    controlFSM.SetState("Follow");
                }
            }

            if (animator != null)
            {
                animator.enabled = true;

                if (!dead)
                {
                    animator.Play("Fly 4");
                }
            }

            receivingHit = false;
            teleporting = false;
            teleportTimer = 0f;
            attackCooldownTimer = 0f;
        }

        private void LateUpdate()
        {
            InControl.InputDevice knightDevice =
                InputManager.GetPlayer1Device();

            if (knightDevice != null)
            {
                knightDevice.RequestActivation();
            }
        }

        private void RestoreFullHealth()
        {
            maxHealth = GrimmchildHUD.GetGrimmchildMaxHealth();

            currentHealth = maxHealth;

            invulnerableAfterHit = false;

            GrimmchildCoopMod.GrimmchildCurrentHealth = currentHealth;

            GrimmchildHUD.SetHealth(currentHealth);

            Modding.Logger.LogDebug(
                "[GrimmchildCoopMod] Grimmchild HP restored: " +
                currentHealth +
                "/" +
                maxHealth);
        }


        private AudioClip GetVanillaTeleportSound(
    string stateName)
        {
            if (controlFSM == null ||
                controlFSM.Fsm == null)
            {
                return null;
            }

            FsmState state =
                controlFSM.Fsm.GetState(stateName);

            if (state == null ||
                state.Actions == null)
            {
                return null;
            }

            foreach (FsmStateAction action in state.Actions)
            {
                AudioPlayerOneShotSingle oneShot =
                    action as AudioPlayerOneShotSingle;

                if (oneShot != null &&
                    oneShot.audioClip != null)
                {
                    AudioClip clip =
                        oneShot.audioClip.Value as AudioClip;

                    if (clip != null)
                        return clip;
                }

                AudioPlay audioPlay =
                    action as AudioPlay;

                if (audioPlay != null &&
                    audioPlay.oneShotClip != null)
                {
                    AudioClip clip =
                        audioPlay.oneShotClip.Value as AudioClip;

                    if (clip != null)
                        return clip;
                }
            }

            return null;
        }

        private void PlayVanillaTeleportSound(
            string stateName)
        {
            AudioClip clip =
                GetVanillaTeleportSound(stateName);

            if (clip == null)
            {
                Modding.Logger.Log(
                    "[GrimmchildCoopMod] No one-shot sound found in: " +
                    stateName);

                return;
            }

            AudioSource.PlayClipAtPoint(
                clip,
                transform.position,
                0.75f);
        }

       

        private void PlayVanillaTeleportBurst(string stateName)
        {
            if (controlFSM == null ||
                controlFSM.Fsm == null)
            {
                return;
            }

            FsmState state =
                controlFSM.Fsm.GetState(stateName);

            if (state == null ||
                state.Actions == null)
            {
                return;
            }

            foreach (FsmStateAction action in state.Actions)
            {
                ActivateGameObject activate =
                    action as ActivateGameObject;

                if (activate == null)
                    continue;

                GameObject effect =
                    controlFSM.Fsm.GetOwnerDefaultTarget(
                        activate.gameObject);

                if (effect == null ||
                    effect == gameObject ||
                    transform.IsChildOf(effect.transform))
                {
                    continue;
                }

                /*
                 * Move the original effect to Grimmchild's
                 * current position without changing its depth.
                 */
                Vector3 effectPosition =
                    effect.transform.position;

                effect.transform.position =
                    new Vector3(
                        transform.position.x,
                        transform.position.y,
                        effectPosition.z);

                /*
                 * Restart the original effect object.
                 */
                effect.SetActive(false);
                effect.SetActive(true);


                return;
            }
        }

        

    }
}
