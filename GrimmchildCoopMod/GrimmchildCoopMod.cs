using GrimmchildCoop;
using InControl;
using Modding;
using System.Collections.Generic;
using UnityEngine;


namespace GrimmchildCoopMod
{
    public class GrimmchildCoopMod :
        Mod,
        IGlobalSettings<GrimmchildSettings>,
        IMenuMod
    {
        private static bool knightRespawnPending;

        public static int GrimmchildCurrentHealth = -1;

        private bool hudCreated;
        public static bool KnightRespawnPending
        {
            get { return knightRespawnPending; }
        }

        public static void CompleteKnightRespawn()
        {
            knightRespawnPending = false;
        }
        private static bool reviveGrimmchildAfterKnightDeath;

        public static bool GrimmchildIsDead { get; private set; }

        public static void SetGrimmchildDead(bool value)
        {
            GrimmchildIsDead = value;
        }

        public static bool ReviveAfterKnightDeathPending
        {
            get { return reviveGrimmchildAfterKnightDeath; }
        }

        public static void CompleteKnightDeathRevive()
        {
            reviveGrimmchildAfterKnightDeath = false;
        }


        private int preparedGrimmInstanceId;


        public static GrimmchildSettings Settings =
            new GrimmchildSettings();



        public override string GetVersion()
        {
            return "1.5.0";
        }

        public override void Initialize()
        {
            ModHooks.GetPlayerIntHook += OnGetPlayerInt;
            ModHooks.HeroUpdateHook += OnHeroUpdate;
            ModHooks.AfterPlayerDeadHook += OnKnightDead;
            ModHooks.BeforeSceneLoadHook += OnBeforeSceneLoad;
            GrimmchildHUD.SetHealth(3);
            Log("GrimmchildCoopMod inicializado.");
        }


        private int OnGetPlayerInt(
            string name,
            int originalValue)
        {
            if (name == "charmCost_40")
                return 0;

            return originalValue;
        }

        private void OnHeroUpdate()
        {
            LockKnightController();

            if (PlayerData.instance == null)
                return;

            PlayerData.instance.SetBool("gotCharm_40", true);
            PlayerData.instance.SetBool("equippedCharm_40", true);
            PlayerData.instance.SetInt("grimmChildLevel", 4);

            if (HeroController.instance == null)
                return;


            GameObject grimm =
                GrimmSprite.GetGrimmchild();

            if (grimm == null)
                return;

            int currentInstanceId =
                grimm.GetInstanceID();

            Player2Controller controller =
                grimm.GetComponent<Player2Controller>();

            if (preparedGrimmInstanceId != currentInstanceId)
            {
                GrimmSprite.DisableAI(grimm);

                if (controller == null)
                {
                    controller =
                        grimm.AddComponent<Player2Controller>();
                }

                preparedGrimmInstanceId =
                    currentInstanceId;

                Log("Grimmchild preparado para Jugador 2.");
            }


            if (reviveGrimmchildAfterKnightDeath && controller != null)
            {
                controller.ReviveAfterKnightDeath();
            }


            if (knightRespawnPending && !reviveGrimmchildAfterKnightDeath && controller != null)
            {
                controller.HandleKnightRespawn();
            }

            if (!hudCreated)
            {
                GrimmchildHUD.Create();

                if (GrimmchildHUD.IsCreated)
                {
                    hudCreated = true;
                }
            }

            if (hudCreated)
            {
                GrimmchildHUD.UpdateHealth();
            }




        }

        private string OnBeforeSceneLoad(string sceneName)
        {
            GrimmchildHUD.OnSceneTransitionStart();

            return sceneName;
        }


        private void LockKnightController()
        {
            InputManager.AssignDevices();

            if (InputHandler.Instance == null ||
                InputHandler.Instance.inputActions == null)
            {
                return;
            }

            InputDevice knightDevice =
                InputManager.GetPlayer1Device();

            if (knightDevice == null)
            {
                knightDevice = InputDevice.Null;
            }

           
            InputHandler.Instance.inputActions.Device =
                knightDevice;

            InputHandler.Instance.gameController =
                knightDevice;

            if (knightDevice != InputDevice.Null)
            {
                knightDevice.RequestActivation();
            }
        }


        private void OnKnightDead()
        {

            knightRespawnPending = true;

            if (GrimmchildIsDead)
            {
                reviveGrimmchildAfterKnightDeath = true;

                Log(
                    "El Caballero murió con Grimmchild muerto. " +
                    "Revivirá al reaparecer.");
            }
            else
            {
                Log(
                    "El Caballero murió con Grimmchild vivo. " +
                    "Grimmchild se sincronizará con el respawn.");
            }
        }





        public void OnLoadGlobal(
            GrimmchildSettings settings)
        {
            Settings = settings ??
                       new GrimmchildSettings();
        }

        public GrimmchildSettings OnSaveGlobal()
        {
            return Settings;
        }

        public bool ToggleButtonInsideMenu
        {
            get { return false; }
        }

        public List<IMenuMod.MenuEntry> GetMenuData(
            IMenuMod.MenuEntry? toggleButtonEntry)
        {
            List<IMenuMod.MenuEntry> menu = new List<IMenuMod.MenuEntry>();



            string[] controllerNames = InputManager.GetConnectedControllerNames();

            if (controllerNames.Length == 1)
            {
                menu.Add(new IMenuMod.MenuEntry
                {
                    Name = "Controller",

                    Description = "Automatic assignment with one controller.",

                    Values = new[]
                    {
                        "Automatic"
                    },

                    Saver = option =>
                    {
                        // Controller assignment is automatic.
                    },

                    Loader = () => 0
                });
            }
            else
            {
                string controller1 =
                    controllerNames.Length > 0
                        ? controllerNames[0]
                        : "Not Connected";

                string controller2 =
                    controllerNames.Length > 1
                        ? controllerNames[1]
                        : "Not Connected";

                menu.Add(new IMenuMod.MenuEntry
                {
                    Name = "Controller",

                    Description = "Choose which controller is used by Grimmchild.",

                    Values = new[]
                    {
                         "1 - " + controller1,
                         "2 - " + controller2
                    },

                    Saver = option =>
                    {
                        GrimmchildCoopMod.Settings.GrimmchildController = option;

                        InputManager.ResetDevices();
                    },

                    Loader = () =>
                    {
                        return GrimmchildCoopMod.Settings.GrimmchildController;
                    }
                });
            }


            menu.Add(new IMenuMod.MenuEntry
            {
                Name = "Grimmchild Damage",

                Description = "Original damage or scaling with the Knight's current nail damage.",

                Values = new[]
                {
                    "Original",
                    "Scale with Nail"
                },

                Saver = option =>
                {
                    Settings.ScaleDamageWithNail =
                        option == 1;
                },

                Loader = () =>
                {
                    return Settings.ScaleDamageWithNail
                        ? 1
                        : 0;
                }
            });

            menu.Add(new IMenuMod.MenuEntry
            {
                Name = "Grimmchild Vulnerability",

                Description =
                "Grimmchild can receive damage",

                Values = new[]
            {
                "Off",
                "On"
            },

                Saver = option =>
                {
                    Settings.GrimmchildVulnerable =
                        option == 1;
                },

                Loader = () =>
                {
                    return Settings.GrimmchildVulnerable
                        ? 1
                        : 0;
                }
            });


            return menu;
        }

        
    }
}
