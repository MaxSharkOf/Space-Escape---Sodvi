#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Aseprite;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using SpaceEscape.Core;
using SpaceEscape.Hazards;
using SpaceEscape.Player;
using SpaceEscape.UI;
using SpaceEscape.World;

namespace SpaceEscape.EditorTools
{
    /// <summary>
    /// Asistente automático que configura sprites Pixel Art (.aseprite y .png),
    /// normaliza AnimationClips, construye Animator Controllers, genera todos los prefabs
    /// y ensambla TitleScene y GameplayScene con PixelPerfectCamera en URP 2D.
    /// </summary>
    public static class SpaceEscapeSetupWizard
    {
        private static readonly Color BgDark = new Color(0.031f, 0.031f, 0.039f, 1f);        // #08080A
        private static readonly Color PanelDark = new Color(0.125f, 0.129f, 0.149f, 0.92f);  // #202126
        private static readonly Color AmberMain = new Color(0.976f, 0.631f, 0.106f, 1f);     // #F9A11B
        private static readonly Color AmberLight = new Color(1.000f, 0.827f, 0.420f, 1f);    // #FFD36B
        private static readonly Color CreamWhite = new Color(0.961f, 0.941f, 0.910f, 1f);    // #F5F0E8

        [MenuItem("Space Escape/Construir Todo el Juego (Assets, Prefabs y Escenas)")]
        public static void BuildEntireGame()
        {
            Debug.Log("[SpaceEscape] Iniciando configuración automática del proyecto...");

            EnsureDirectory("Assets/Animations/Clips");
            EnsureDirectory("Assets/Art/Palettes");

            ConfigureAsepriteAssets();
            ConfigurePngTextures();
            AssetDatabase.Refresh();

            QualitySettings.antiAliasing = 0;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;

            AnimatorController playerAnim = BuildPlayerAnimatorController();
            AnimatorController shieldAnim = BuildSimpleLoopAnimator("Assets/Art/Character/RG bubble.aseprite", "Assets/Animations/BubbleShield.controller", "Assets/Animations/Clips/BubbleShield.anim", true);
            AnimatorController starAnim = BuildSimpleLoopAnimator("Assets/Art/UI/Estrella 1.aseprite", "Assets/Animations/StarLoop.controller", "Assets/Animations/Clips/StarLoop.anim", true);
            AnimatorController rocaVertAnim = BuildSimpleLoopAnimator("Assets/Art/Obstacles/RG Roca 32x64.aseprite", "Assets/Animations/RocaVerticalLoop.controller", "Assets/Animations/Clips/RocaVertical.anim", true);

            GameObject playerPrefab = BuildPlayerPrefab(playerAnim, shieldAnim);
            GameObject rocaVertPrefab = BuildRockPrefab("Assets/Art/Obstacles/RG Roca 32x64.aseprite", "Assets/Prefabs/Obstacles/RocaVertical.prefab", new Vector2(0.85f, 1.85f), rocaVertAnim);
            GameObject rocaHorizPrefab = BuildRockPrefab("Assets/Art/Obstacles/RG Roca 64x32.aseprite", "Assets/Prefabs/Obstacles/RocaHorizontal.prefab", new Vector2(1.85f, 0.85f), null);
            MeteorHazard meteorPrefab = BuildMeteorPrefab("Assets/Art/Obstacles/RG Roca 64x32.aseprite", "Assets/Prefabs/Obstacles/Meteoro.prefab");

            Sprite tileSprite = LoadFirstSprite("Assets/Art/Tiles/Tile Arena.aseprite") ?? LoadFirstSprite("Assets/Art/Tiles/image0.png");

            LevelChunk startChunk = BuildChunkPrefab("Chunk_Start", tileSprite, rocaVertPrefab, rocaHorizPrefab, ChunkDifficulty.Easy, false, false, false, false);
            LevelChunk easyLow = BuildChunkPrefab("Chunk_Easy_LowRock", tileSprite, rocaVertPrefab, rocaHorizPrefab, ChunkDifficulty.Easy, false, true, false, false);
            LevelChunk easyTall = BuildChunkPrefab("Chunk_Easy_TallRock", tileSprite, rocaVertPrefab, rocaHorizPrefab, ChunkDifficulty.Easy, false, false, true, false);
            LevelChunk medPit = BuildChunkPrefab("Chunk_Medium_Pit", tileSprite, rocaVertPrefab, rocaHorizPrefab, ChunkDifficulty.Medium, true, true, false, false);
            LevelChunk hardCombo = BuildChunkPrefab("Chunk_Hard_Corridor", tileSprite, rocaVertPrefab, rocaHorizPrefab, ChunkDifficulty.Hard, true, false, true, true);

            List<LevelChunk> poolChunks = new List<LevelChunk> { easyLow, easyTall, medPit, hardCombo };

            Material sandParticleMat = BuildSandParticleMaterial();

            BuildTitleScene(starAnim);
            BuildGameplayScene(playerPrefab, startChunk, poolChunks, meteorPrefab, starAnim, sandParticleMat);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene("Assets/Scenes/TitleScene.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/GameplayScene.unity", true)
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[SpaceEscape] Proyecto ensamblado con éxito. Escenas listas: TitleScene.unity y GameplayScene.unity.");
        }

        private static void EnsureDirectory(string assetFolder)
        {
            if (!AssetDatabase.IsValidFolder(assetFolder))
            {
                Directory.CreateDirectory(assetFolder);
                AssetDatabase.Refresh();
            }
        }

        private static void ConfigureAsepriteAssets()
        {
            string[] aseFiles = Directory.GetFiles("Assets/Art", "*.aseprite", SearchOption.AllDirectories);
            foreach (string rawPath in aseFiles)
            {
                string assetPath = rawPath.Replace('\\', '/');
                AsepriteImporter ase = AssetImporter.GetAtPath(assetPath) as AsepriteImporter;
                if (ase == null) continue;

                ase.importMode = FileImportModes.AnimatedSprite;
                ase.layerImportMode = LayerImportModes.MergeFrame;
                ase.spritePixelsPerUnit = 32f;
                ase.filterMode = FilterMode.Point;
                ase.mipmapEnabled = false;
                ase.generateAnimationClips = true;
                ase.pivotSpace = PivotSpaces.Canvas;
                ase.pivotAlignment = SpriteAlignment.Center;

                TextureImporterPlatformSettings ps = ase.GetImporterPlatformSettings(BuildTarget.NoTarget);
                ps.textureCompression = TextureImporterCompression.Uncompressed;
                ase.SetImporterPlatformSettings(ps);

                ase.SaveAndReimport();
            }
        }

        private static void ConfigurePngTextures()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art" });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".png", System.StringComparison.OrdinalIgnoreCase)) continue;

                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;

                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 32f;
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
        }

        private static Sprite LoadFirstSprite(string assetPath)
        {
            Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            if (subAssets == null) return null;
            return subAssets.OfType<Sprite>().FirstOrDefault();
        }

        private static Sprite[] LoadAllSprites(string assetPath)
        {
            Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            if (subAssets == null) return System.Array.Empty<Sprite>();
            return subAssets.OfType<Sprite>().ToArray();
        }

        private static AnimationClip LoadFirstClip(string assetPath)
        {
            Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            if (subAssets == null) return null;
            return subAssets.OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"));
        }

        /// <summary>
        /// Normaliza un clip importado desde Aseprite vinculando las curvas de m_Sprite al objeto raíz ("")
        /// y configurando explícitamente si debe hacer loop o reproducirse una sola vez.
        /// </summary>
        private static AnimationClip CreateNormalizedClip(string asePath, string outAssetPath, bool loop)
        {
            AnimationClip src = LoadFirstClip(asePath);
            AnimationClip clip = new AnimationClip();
            clip.frameRate = src != null && src.frameRate > 0f ? src.frameRate : 12f;

            if (src != null)
            {
                EditorCurveBinding[] bindings = AnimationUtility.GetObjectReferenceCurveBindings(src);
                EditorCurveBinding spriteBinding = bindings.FirstOrDefault(b => b.propertyName == "m_Sprite");
                if (!string.IsNullOrEmpty(spriteBinding.propertyName))
                {
                    ObjectReferenceKeyframe[] keys = AnimationUtility.GetObjectReferenceCurve(src, spriteBinding);
                    EditorCurveBinding rootBinding = EditorCurveBinding.PPtrCurve(string.Empty, typeof(SpriteRenderer), "m_Sprite");
                    AnimationUtility.SetObjectReferenceCurve(clip, rootBinding, keys);
                }
            }
            else
            {
                Sprite[] sprites = LoadAllSprites(asePath);
                if (sprites.Length > 0)
                {
                    EditorCurveBinding rootBinding = EditorCurveBinding.PPtrCurve(string.Empty, typeof(SpriteRenderer), "m_Sprite");
                    ObjectReferenceKeyframe[] keys = new ObjectReferenceKeyframe[sprites.Length];
                    float step = 1f / clip.frameRate;
                    for (int i = 0; i < sprites.Length; i++)
                    {
                        keys[i] = new ObjectReferenceKeyframe { time = i * step, value = sprites[i] };
                    }
                    AnimationUtility.SetObjectReferenceCurve(clip, rootBinding, keys);
                }
            }

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            AnimationClip existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(outAssetPath);
            if (existing != null)
            {
                EditorUtility.CopySerialized(clip, existing);
                EditorUtility.SetDirty(existing);
                return existing;
            }

            AssetDatabase.CreateAsset(clip, outAssetPath);
            return clip;
        }

        private static AnimatorController BuildSimpleLoopAnimator(string asepritePath, string controllerPath, string clipOutPath, bool loop)
        {
            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            AnimationClip clip = CreateNormalizedClip(asepritePath, clipOutPath, loop);
            if (clip != null)
            {
                var state = ctrl.layers[0].stateMachine.AddState("Loop");
                state.motion = clip;
                ctrl.layers[0].stateMachine.defaultState = state;
            }
            return ctrl;
        }

        private static AnimatorController BuildPlayerAnimatorController()
        {
            const string path = "Assets/Animations/RooberGoober.controller";
            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);

            ctrl.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("VelocityY", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("IsGliding", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("IsCrouching", AnimatorControllerParameterType.Bool);

            AnimatorStateMachine sm = ctrl.layers[0].stateMachine;

            AnimatorState stIdle = sm.AddState("Idle");
            AnimatorState stCrouch = sm.AddState("Crouch");
            AnimatorState stJump = sm.AddState("Jump");
            AnimatorState stFall = sm.AddState("Fall");
            AnimatorState stDeploy = sm.AddState("Deploy");
            AnimatorState stFlight = sm.AddState("Flight");
            AnimatorState stRetract = sm.AddState("Retract");

            stIdle.motion = CreateNormalizedClip("Assets/Art/Character/RG idle.aseprite", "Assets/Animations/Clips/RG_Idle.anim", true);
            stCrouch.motion = CreateNormalizedClip("Assets/Art/Character/RG dl.aseprite", "Assets/Animations/Clips/RG_Crouch.anim", true);
            stJump.motion = CreateNormalizedClip("Assets/Art/Character/RG jump.aseprite", "Assets/Animations/Clips/RG_Jump.anim", false);
            stFall.motion = CreateNormalizedClip("Assets/Art/Character/RG fall.aseprite", "Assets/Animations/Clips/RG_Fall.anim", true);
            stDeploy.motion = CreateNormalizedClip("Assets/Art/Character/RG despliegue.aseprite", "Assets/Animations/Clips/RG_Deploy.anim", false);
            stFlight.motion = CreateNormalizedClip("Assets/Art/Character/RG vuelo.aseprite", "Assets/Animations/Clips/RG_Flight.anim", true);
            stRetract.motion = CreateNormalizedClip("Assets/Art/Character/RG repliegue.aseprite", "Assets/Animations/Clips/RG_Retract.anim", false);

            sm.defaultState = stIdle;

            // Idle <-> Crouch
            var tIdleToCrouch = stIdle.AddTransition(stCrouch);
            tIdleToCrouch.hasExitTime = false;
            tIdleToCrouch.duration = 0f;
            tIdleToCrouch.AddCondition(AnimatorConditionMode.If, 0, "IsCrouching");

            var tCrouchToIdle = stCrouch.AddTransition(stIdle);
            tCrouchToIdle.hasExitTime = false;
            tCrouchToIdle.duration = 0f;
            tCrouchToIdle.AddCondition(AnimatorConditionMode.IfNot, 0, "IsCrouching");

            // Ground -> Jump / Fall
            var tIdleToJump = stIdle.AddTransition(stJump);
            tIdleToJump.hasExitTime = false;
            tIdleToJump.duration = 0f;
            tIdleToJump.AddCondition(AnimatorConditionMode.IfNot, 0, "IsGrounded");
            tIdleToJump.AddCondition(AnimatorConditionMode.Greater, 0.1f, "VelocityY");

            var tIdleToFall = stIdle.AddTransition(stFall);
            tIdleToFall.hasExitTime = false;
            tIdleToFall.duration = 0f;
            tIdleToFall.AddCondition(AnimatorConditionMode.IfNot, 0, "IsGrounded");
            tIdleToFall.AddCondition(AnimatorConditionMode.Less, -0.1f, "VelocityY");

            // Jump -> Fall / Ground / Glide
            var tJumpToFall = stJump.AddTransition(stFall);
            tJumpToFall.hasExitTime = false;
            tJumpToFall.duration = 0f;
            tJumpToFall.AddCondition(AnimatorConditionMode.Less, -0.1f, "VelocityY");

            var tJumpToIdle = stJump.AddTransition(stIdle);
            tJumpToIdle.hasExitTime = false;
            tJumpToIdle.duration = 0f;
            tJumpToIdle.AddCondition(AnimatorConditionMode.If, 0, "IsGrounded");

            var tJumpToDeploy = stJump.AddTransition(stDeploy);
            tJumpToDeploy.hasExitTime = false;
            tJumpToDeploy.duration = 0f;
            tJumpToDeploy.AddCondition(AnimatorConditionMode.If, 0, "IsGliding");

            // Fall -> Ground / Glide
            var tFallToIdle = stFall.AddTransition(stIdle);
            tFallToIdle.hasExitTime = false;
            tFallToIdle.duration = 0f;
            tFallToIdle.AddCondition(AnimatorConditionMode.If, 0, "IsGrounded");

            var tFallToDeploy = stFall.AddTransition(stDeploy);
            tFallToDeploy.hasExitTime = false;
            tFallToDeploy.duration = 0f;
            tFallToDeploy.AddCondition(AnimatorConditionMode.If, 0, "IsGliding");

            // Deploy -> Flight -> Retract -> Fall/Idle
            var tDeployToFlight = stDeploy.AddTransition(stFlight);
            tDeployToFlight.hasExitTime = true;
            tDeployToFlight.exitTime = 0.9f;
            tDeployToFlight.duration = 0f;

            var tFlightToRetract = stFlight.AddTransition(stRetract);
            tFlightToRetract.hasExitTime = false;
            tFlightToRetract.duration = 0f;
            tFlightToRetract.AddCondition(AnimatorConditionMode.IfNot, 0, "IsGliding");

            var tDeployToRetract = stDeploy.AddTransition(stRetract);
            tDeployToRetract.hasExitTime = false;
            tDeployToRetract.duration = 0f;
            tDeployToRetract.AddCondition(AnimatorConditionMode.IfNot, 0, "IsGliding");

            var tRetractToIdle = stRetract.AddTransition(stIdle);
            tRetractToIdle.hasExitTime = false;
            tRetractToIdle.duration = 0f;
            tRetractToIdle.AddCondition(AnimatorConditionMode.If, 0, "IsGrounded");

            var tRetractToFall = stRetract.AddTransition(stFall);
            tRetractToFall.hasExitTime = true;
            tRetractToFall.exitTime = 0.9f;
            tRetractToFall.duration = 0f;

            return ctrl;
        }

        private static GameObject BuildPlayerPrefab(AnimatorController playerAnim, AnimatorController shieldAnim)
        {
            GameObject root = new GameObject("RooberGoober");
            root.tag = "Player";
            int playerLayer = LayerMask.NameToLayer("Player");
            if (playerLayer >= 0) root.layer = playerLayer;

            SpriteRenderer sr = root.AddComponent<SpriteRenderer>();
            sr.sprite = LoadFirstSprite("Assets/Art/Character/RG idle.aseprite");
            sr.sortingLayerName = "Player";

            Animator anim = root.AddComponent<Animator>();
            anim.runtimeAnimatorController = playerAnim;

            Rigidbody2D rb = root.AddComponent<Rigidbody2D>();
            rb.gravityScale = 2.8f;
            rb.freezeRotation = true;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            BoxCollider2D col = root.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.72f, 0.85f);
            col.offset = new Vector2(0f, -0.05f);

            root.AddComponent<PlayerController>();
            root.AddComponent<PlayerHealth>();
            PlayerShield shield = root.AddComponent<PlayerShield>();
            root.AddComponent<PlayerAnimator>();

            GameObject bubbleObj = new GameObject("ShieldBubble");
            bubbleObj.transform.SetParent(root.transform, false);
            SpriteRenderer bsr = bubbleObj.AddComponent<SpriteRenderer>();
            bsr.sprite = LoadFirstSprite("Assets/Art/Character/RG bubble.aseprite");
            bsr.sortingLayerName = "PlayerShield";
            bsr.color = new Color(1f, 0.90f, 0.70f, 0.55f);
            Animator bAnim = bubbleObj.AddComponent<Animator>();
            bAnim.runtimeAnimatorController = shieldAnim;
            bubbleObj.SetActive(false);

            shield.SetShieldVisual(bubbleObj);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, "Assets/Prefabs/Player/RooberGoober.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildRockPrefab(string asePath, string prefabPath, Vector2 colliderSize, AnimatorController animCtrl)
        {
            GameObject obj = new GameObject(Path.GetFileNameWithoutExtension(prefabPath));
            obj.tag = "Obstacle";
            int layer = LayerMask.NameToLayer("Obstacle");
            if (layer >= 0) obj.layer = layer;

            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = LoadFirstSprite(asePath);
            sr.sortingLayerName = "Obstacles";

            if (animCtrl != null)
            {
                Animator anim = obj.AddComponent<Animator>();
                anim.runtimeAnimatorController = animCtrl;
            }

            BoxCollider2D col = obj.AddComponent<BoxCollider2D>();
            col.size = colliderSize;

            obj.AddComponent<ObstacleHazard>();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(obj, prefabPath);
            Object.DestroyImmediate(obj);
            return prefab;
        }

        private static MeteorHazard BuildMeteorPrefab(string asePath, string prefabPath)
        {
            GameObject obj = new GameObject("Meteoro");
            obj.tag = "Hazard";
            int layer = LayerMask.NameToLayer("Hazard");
            if (layer >= 0) obj.layer = layer;

            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = LoadFirstSprite(asePath);
            sr.sortingLayerName = "Obstacles";
            sr.color = AmberMain;
            obj.transform.localScale = new Vector3(0.55f, 0.55f, 1f);

            CircleCollider2D col = obj.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.45f;

            obj.AddComponent<MeteorHazard>();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(obj, prefabPath);
            Object.DestroyImmediate(obj);
            return prefab.GetComponent<MeteorHazard>();
        }

        private static LevelChunk BuildChunkPrefab(
            string chunkName,
            Sprite floorTile,
            GameObject rocaVert,
            GameObject rocaHoriz,
            ChunkDifficulty difficulty,
            bool hasPit,
            bool hasLowRock,
            bool hasTallRock,
            bool hasHighObstacle)
        {
            GameObject root = new GameObject(chunkName);
            LevelChunk chunk = root.AddComponent<LevelChunk>();
            chunk.Configure(16f, difficulty);

            int groundLayer = LayerMask.NameToLayer("Ground");
            float floorY = -3.5f;

            for (int x = 0; x < 16; x++)
            {
                if (hasPit && x >= 6 && x <= 8) continue;

                GameObject tile = new GameObject($"Floor_{x}");
                tile.transform.SetParent(root.transform, false);
                tile.transform.localPosition = new Vector3(x + 0.5f, floorY, 0f);
                tile.tag = "Ground";
                if (groundLayer >= 0) tile.layer = groundLayer;

                SpriteRenderer sr = tile.AddComponent<SpriteRenderer>();
                sr.sprite = floorTile;
                sr.sortingLayerName = "Terrain";

                BoxCollider2D col = tile.AddComponent<BoxCollider2D>();
                col.size = Vector2.one;
            }

            if (hasLowRock && rocaHoriz != null)
            {
                GameObject r = (GameObject)PrefabUtility.InstantiatePrefab(rocaHoriz, root.transform);
                r.transform.localPosition = new Vector3(hasPit ? 12.5f : 7.5f, floorY + 0.95f, 0f);
            }

            if (hasTallRock && rocaVert != null)
            {
                GameObject r = (GameObject)PrefabUtility.InstantiatePrefab(rocaVert, root.transform);
                r.transform.localPosition = new Vector3(hasPit ? 12.5f : 11.5f, floorY + 1.45f, 0f);
            }

            if (hasHighObstacle && rocaHoriz != null)
            {
                GameObject r = (GameObject)PrefabUtility.InstantiatePrefab(rocaHoriz, root.transform);
                r.transform.localPosition = new Vector3(3.2f, floorY + 1.68f, 0f);
            }

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"Assets/Prefabs/Chunks/{chunkName}.prefab");
            Object.DestroyImmediate(root);
            return prefab.GetComponent<LevelChunk>();
        }

        private static Material BuildSandParticleMaterial()
        {
            const string matPath = "Assets/Art/Palettes/SandParticle.mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default")
                         ?? Shader.Find("Universal Render Pipeline/Particles/Unlit")
                         ?? Shader.Find("Sprites/Default");

            Material mat = existing != null ? existing : new Material(shader);
            mat.shader = shader;
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/UI/WhitePixel.png");
            if (tex != null)
            {
                mat.mainTexture = tex;
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            }
            mat.color = Color.white;

            if (existing == null)
            {
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else
            {
                EditorUtility.SetDirty(mat);
            }
            return mat;
        }

        private static AudioManager CreateAudioManagerInScene()
        {
            GameObject audioObj = new GameObject("AudioManager");
            AudioManager am = audioObj.AddComponent<AudioManager>();

            AudioClip titleMusic = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Music/RG title.mp3");
            AudioClip level1Music = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Music/RG N1.mp3");
            AudioClip jumpClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/Salto Roober Goober FX.wav");
            AudioClip landClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/Caída Roober Goober FX.wav");
            AudioClip flightClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/Vuelo Roober Goober FX.wav");
            AudioClip shieldClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/Escudo Roober Goober FX.wav");
            AudioClip imp1 = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/Impacto1 Roober Goober FX.wav");
            AudioClip imp2 = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/SFX/Impacto 2 Roober Goober FX.wav");

            am.ConfigureClips(titleMusic, new[] { level1Music }, jumpClip, landClip, flightClip, shieldClip, imp1, imp2);
            return am;
        }

        private static PixelPerfectCamera ConfigurePixelPerfectCamera(Camera cam)
        {
            const int refResX = 640;
            const int refResY = 360;
            const int targetPPU = 32;

            cam.orthographic = true;
            cam.orthographicSize = (refResY / 2f) / targetPPU; // 5.625f
            cam.allowHDR = false;
            cam.allowMSAA = false;
            cam.allowDynamicResolution = false;

            PixelPerfectCamera pp = cam.gameObject.GetComponent<PixelPerfectCamera>()
                                 ?? cam.gameObject.AddComponent<PixelPerfectCamera>();
            pp.assetsPPU = targetPPU;
            pp.refResolutionX = refResX;
            pp.refResolutionY = refResY;
            pp.gridSnapping = PixelPerfectCamera.GridSnapping.PixelSnapping;
            pp.cropFrame = PixelPerfectCamera.CropFrame.Windowbox;
            return pp;
        }

        private static void SpawnStars(Transform parent, AnimatorController starAnim, bool addParallax)
        {
            Sprite starSprite = LoadFirstSprite("Assets/Art/UI/Estrella 1.aseprite");
            Vector2[] positions = addParallax
                ? new[]
                {
                    new Vector2(-7.5f, 3.6f), new Vector2(-4.2f, 2.0f), new Vector2(-1.5f, 4.1f),
                    new Vector2(2.3f, 2.8f), new Vector2(5.8f, 3.7f), new Vector2(8.1f, 1.4f),
                    new Vector2(-6.5f, -0.3f), new Vector2(4.0f, 0.4f), new Vector2(0.5f, 1.2f)
                }
                : new[]
                {
                    // Fuera del área central del logo Space Escape para no cruzar por detrás de las letras
                    new Vector2(-8.2f, 3.9f), new Vector2(-6.8f, 1.2f), new Vector2(-8.5f, -2.2f),
                    new Vector2(-5.4f, -3.6f), new Vector2(7.8f, 4.1f), new Vector2(6.9f, 1.1f),
                    new Vector2(8.4f, -1.8f), new Vector2(5.5f, -3.5f), new Vector2(0.0f, -4.4f)
                };

            for (int i = 0; i < positions.Length; i++)
            {
                GameObject star = new GameObject($"Star_{i}");
                star.transform.SetParent(parent, false);
                star.transform.position = new Vector3(positions[i].x, positions[i].y, 0f);
                SpriteRenderer sr = star.AddComponent<SpriteRenderer>();
                sr.sprite = starSprite;
                sr.sortingLayerName = "ParallaxStars";
                if (starAnim != null)
                {
                    Animator a = star.AddComponent<Animator>();
                    a.runtimeAnimatorController = starAnim;
                }
                if (addParallax)
                {
                    ParallaxLayer pl = star.AddComponent<ParallaxLayer>();
                    pl.Configure(0.15f + (i % 3) * 0.08f, -11f, 11f, -1.5f, 4.6f);
                }
            }
        }

        private static void BuildTitleScene(AnimatorController starAnim)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            Camera cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = BgDark;
            camObj.transform.position = new Vector3(0f, 0f, -10f);
            camObj.AddComponent<AudioListener>();
            camObj.AddComponent<UniversalAdditionalCameraData>();
            ConfigurePixelPerfectCamera(cam);

            CreateGlobalLight2D();

            new GameObject("InputReader").AddComponent<InputReader>();
            CreateAudioManagerInScene();

            GameObject bgRoot = new GameObject("StarsBackground");
            SpawnStars(bgRoot.transform, starAnim, addParallax: false);

            Canvas canvas = CreateScreenCanvas("TitleCanvas");
            CreateEventSystem();

            // Logo Space Escape animado
            GameObject logoObj = new GameObject("Logo");
            logoObj.transform.SetParent(canvas.transform, false);
            Image logoImg = logoObj.AddComponent<Image>();
            Sprite[] logoFrames = LoadAllSprites("Assets/Art/UI/Logo Space Escape.aseprite");
            if (logoFrames.Length > 0) logoImg.sprite = logoFrames[0];
            logoImg.preserveAspect = true;
            UISpriteLoop logoLoop = logoObj.AddComponent<UISpriteLoop>();
            logoLoop.SetFrames(logoFrames, 8f);
            RectTransform logoRt = logoObj.GetComponent<RectTransform>();
            logoRt.anchorMin = new Vector2(0.5f, 0.72f);
            logoRt.anchorMax = new Vector2(0.5f, 0.72f);
            logoRt.sizeDelta = new Vector2(640f, 200f);

            TitleMenuController titleCtrl = canvas.gameObject.AddComponent<TitleMenuController>();

            Text playTxt = CreateMenuButton(canvas.transform, "JUGAR", new Vector2(0f, -55f), titleCtrl.OnPlayClicked);
            Text ctrlTxt = CreateMenuButton(canvas.transform, "CONTROLES", new Vector2(0f, -125f), titleCtrl.OnControlsClicked);
            Text quitTxt = CreateMenuButton(canvas.transform, "SALIR", new Vector2(0f, -195f), titleCtrl.OnQuitClicked);

            // Controls Overlay (completamente opaco para que no se vea el logo detrás)
            GameObject ctrlOverlay = new GameObject("ControlsOverlay");
            ctrlOverlay.transform.SetParent(canvas.transform, false);
            Image bgPanel = ctrlOverlay.AddComponent<Image>();
            bgPanel.sprite = LoadFirstSprite("Assets/Art/UI/WhitePixel.png");
            bgPanel.color = new Color(0.031f, 0.031f, 0.039f, 1.0f);
            Button closeBtn = ctrlOverlay.AddComponent<Button>();
            UnityEventTools.AddPersistentListener(closeBtn.onClick, titleCtrl.CloseControls);
            RectTransform ovRt = ctrlOverlay.GetComponent<RectTransform>();
            ovRt.anchorMin = Vector2.zero;
            ovRt.anchorMax = Vector2.one;
            ovRt.offsetMin = Vector2.zero;
            ovRt.offsetMax = Vector2.zero;

            GameObject ctrlImgObj = new GameObject("ControlsSprite");
            ctrlImgObj.transform.SetParent(ctrlOverlay.transform, false);
            Image cImg = ctrlImgObj.AddComponent<Image>();
            cImg.sprite = LoadFirstSprite("Assets/Art/UI/Menú Pausa5.png");
            cImg.preserveAspect = true;
            cImg.raycastTarget = false;
            RectTransform ciRt = ctrlImgObj.GetComponent<RectTransform>();
            ciRt.sizeDelta = new Vector2(560f, 440f);

            Text hintTxt = CreateHudText(ctrlOverlay.transform, "PULSA ESC / ENTER O CLIC PARA VOLVER", new Vector2(0.5f, 0.1f), Vector2.zero, 20, AmberLight);
            hintTxt.raycastTarget = false;
            ctrlOverlay.SetActive(false);

            titleCtrl.ConfigureUI(new[] { playTxt, ctrlTxt, quitTxt }, ctrlOverlay);

            EditorSceneManager.SaveScene(scene, "Assets/Scenes/TitleScene.unity");
        }

        private static void BuildGameplayScene(
            GameObject playerPrefab,
            LevelChunk startChunk,
            List<LevelChunk> poolChunks,
            MeteorHazard meteorPrefab,
            AnimatorController starAnim,
            Material sandParticleMat)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            Camera cam = camObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = BgDark;
            camObj.transform.position = new Vector3(0f, 0f, -10f);
            camObj.AddComponent<AudioListener>();
            camObj.AddComponent<UniversalAdditionalCameraData>();
            camObj.AddComponent<CameraShake2D>();
            ConfigurePixelPerfectCamera(cam);

            CreateGlobalLight2D();

            GameObject managers = new GameObject("Managers");
            managers.AddComponent<InputReader>();
            managers.AddComponent<GameManager>();
            managers.AddComponent<ScoreManager>();
            managers.AddComponent<DifficultyScaler>();
            CreateAudioManagerInScene();

            GameObject bgRoot = new GameObject("ParallaxStars");
            SpawnStars(bgRoot.transform, starAnim, addParallax: true);

            GameObject genObj = new GameObject("LevelGenerator");
            LevelGenerator gen = genObj.AddComponent<LevelGenerator>();
            gen.SetPrefabs(startChunk, poolChunks, meteorPrefab);

            // Sandstorm Hazard + Particle System (material URP asignado + prewarm en pantalla)
            GameObject stormObj = new GameObject("SandstormHazard");
            SandstormHazard storm = stormObj.AddComponent<SandstormHazard>();
            ParticleSystem ps = stormObj.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.prewarm = true;
            main.startColor = AmberLight;
            main.startSize = 0.16f;
            main.startSpeed = 14f;
            main.startLifetime = 2.0f;
            var emission = ps.emission;
            emission.rateOverTime = 110f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(24f, 11f, 1f);
            ParticleSystemRenderer psRenderer = stormObj.GetComponent<ParticleSystemRenderer>();
            if (psRenderer != null)
            {
                psRenderer.sharedMaterial = sandParticleMat;
                psRenderer.sortingLayerName = "HazardsVFX";
            }
            stormObj.transform.position = new Vector3(2f, 0f, 0f);
            stormObj.transform.rotation = Quaternion.Euler(0f, 0f, 180f);
            storm.SetParticleSystem(ps);

            // KillZones (Abismo inferior + borde izquierdo fuera de 640x360)
            CreateKillZone("KillZone_Bottom", new Vector3(0f, -6.8f, 0f), new Vector2(30f, 1.5f));
            CreateKillZone("KillZone_Left", new Vector3(-11.5f, 0f, 0f), new Vector2(1.5f, 18f));

            // Player
            GameObject player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            player.transform.position = new Vector3(-3.5f, -2.0f, 0f);

            // UI Canvas (HUD + Pause + GameOver)
            Canvas canvas = CreateScreenCanvas("GameplayCanvas");
            CreateEventSystem();

            BuildGameplayHUD(canvas.transform);
            BuildPauseUI(canvas.transform);
            BuildGameOverUI(canvas.transform);

            EditorSceneManager.SaveScene(scene, "Assets/Scenes/GameplayScene.unity");
        }

        private static void CreateKillZone(string name, Vector3 pos, Vector2 size)
        {
            GameObject kz = new GameObject(name);
            kz.tag = "KillZone";
            int layer = LayerMask.NameToLayer("KillZone");
            if (layer >= 0) kz.layer = layer;
            kz.transform.position = pos;
            BoxCollider2D col = kz.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = size;
            kz.AddComponent<KillZone>();
        }

        private static void BuildGameplayHUD(Transform canvasParent)
        {
            GameObject hudObj = new GameObject("HUD");
            hudObj.transform.SetParent(canvasParent, false);
            RectTransform hudRt = hudObj.AddComponent<RectTransform>();
            hudRt.anchorMin = Vector2.zero;
            hudRt.anchorMax = Vector2.one;
            hudRt.offsetMin = Vector2.zero;
            hudRt.offsetMax = Vector2.zero;

            // Sandstorm Amber Tint Overlay
            GameObject tintObj = new GameObject("SandstormTint");
            tintObj.transform.SetParent(hudObj.transform, false);
            Image tintImg = tintObj.AddComponent<Image>();
            tintImg.sprite = LoadFirstSprite("Assets/Art/UI/WhitePixel.png");
            tintImg.color = new Color(0.976f, 0.631f, 0.106f, 0.08f);
            tintImg.raycastTarget = false;
            RectTransform tintRt = tintObj.GetComponent<RectTransform>();
            tintRt.anchorMin = Vector2.zero;
            tintRt.anchorMax = Vector2.one;
            tintRt.offsetMin = Vector2.zero;
            tintRt.offsetMax = Vector2.zero;
            tintObj.SetActive(false);

            Text distTxt = CreateHudText(hudObj.transform, "0 m", new Vector2(0f, 1f), new Vector2(140f, -35f), 32, CreamWhite);
            Text bestTxt = CreateHudText(hudObj.transform, "MAX: 0 m", new Vector2(0f, 1f), new Vector2(140f, -72f), 20, AmberLight);
            Text stormTxt = CreateHudText(hudObj.transform, "! TORMENTA DE ARENA !", new Vector2(0.5f, 1f), new Vector2(0f, -40f), 26, AmberMain);
            stormTxt.gameObject.SetActive(false);

            Image hpFill = CreateBar(hudObj.transform, "HP", new Vector2(-150f, -35f), CreamWhite);
            Image shFill = CreateBar(hudObj.transform, "ESCUDO", new Vector2(-150f, -70f), AmberMain);
            Image flFill = CreateBar(hudObj.transform, "PROPULSOR", new Vector2(-150f, -105f), AmberLight);

            HUDController hud = hudObj.AddComponent<HUDController>();
            hud.ConfigureUI(distTxt, bestTxt, stormTxt, hpFill, shFill, flFill, tintImg);
        }

        private static void BuildPauseUI(Transform canvasParent)
        {
            GameObject pauseCtrlObj = new GameObject("PauseMenu");
            pauseCtrlObj.transform.SetParent(canvasParent, false);
            RectTransform pRt = pauseCtrlObj.AddComponent<RectTransform>();
            pRt.anchorMin = Vector2.zero;
            pRt.anchorMax = Vector2.one;
            pRt.offsetMin = Vector2.zero;
            pRt.offsetMax = Vector2.zero;

            PauseMenuController ctrl = pauseCtrlObj.AddComponent<PauseMenuController>();

            GameObject rootPanel = new GameObject("PauseRoot");
            rootPanel.transform.SetParent(pauseCtrlObj.transform, false);
            Image bg = rootPanel.AddComponent<Image>();
            bg.sprite = LoadFirstSprite("Assets/Art/UI/WhitePixel.png");
            bg.color = PanelDark;
            Button backdropBtn = rootPanel.AddComponent<Button>();
            UnityEventTools.AddPersistentListener(backdropBtn.onClick, ctrl.CloseControlsPanel);
            RectTransform rRt = rootPanel.GetComponent<RectTransform>();
            rRt.anchorMin = Vector2.zero;
            rRt.anchorMax = Vector2.one;
            rRt.offsetMin = Vector2.zero;
            rRt.offsetMax = Vector2.zero;

            GameObject imgObj = new GameObject("PauseSprite");
            imgObj.transform.SetParent(rootPanel.transform, false);
            Image menuImg = imgObj.AddComponent<Image>();
            menuImg.preserveAspect = true;
            menuImg.raycastTarget = false;
            RectTransform miRt = imgObj.GetComponent<RectTransform>();
            miRt.sizeDelta = new Vector2(560f, 440f);

            Sprite[] opts =
            {
                LoadFirstSprite("Assets/Art/UI/Menú Pausa1.png"),
                LoadFirstSprite("Assets/Art/UI/Menú Pausa2.png"),
                LoadFirstSprite("Assets/Art/UI/Menú Pausa3.png"),
                LoadFirstSprite("Assets/Art/UI/Menú Pausa4.png")
            };
            Sprite controls = LoadFirstSprite("Assets/Art/UI/Menú Pausa5.png");
            menuImg.sprite = opts[0];

            // Zonas clicables sobre las 4 opciones de Menú Pausa1..4.png
            CreateTransparentHitArea(imgObj.transform, "Hit_Continue", new Vector2(0f, 32f), new Vector2(360f, 42f), ctrl.OnContinueClicked);
            CreateTransparentHitArea(imgObj.transform, "Hit_Restart", new Vector2(0f, -12f), new Vector2(360f, 42f), ctrl.OnRestartClicked);
            CreateTransparentHitArea(imgObj.transform, "Hit_Controls", new Vector2(0f, -56f), new Vector2(360f, 42f), ctrl.OnControlsClicked);
            CreateTransparentHitArea(imgObj.transform, "Hit_Exit", new Vector2(0f, -100f), new Vector2(360f, 42f), ctrl.OnExitClicked);

            ctrl.ConfigureUI(rootPanel, menuImg, opts, controls);
            rootPanel.SetActive(false);
        }

        private static void BuildGameOverUI(Transform canvasParent)
        {
            GameObject goCtrlObj = new GameObject("GameOverMenu");
            goCtrlObj.transform.SetParent(canvasParent, false);
            RectTransform rt = goCtrlObj.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            GameObject rootPanel = new GameObject("GameOverRoot");
            rootPanel.transform.SetParent(goCtrlObj.transform, false);
            Image bg = rootPanel.AddComponent<Image>();
            bg.sprite = LoadFirstSprite("Assets/Art/UI/WhitePixel.png");
            bg.color = PanelDark;
            RectTransform rRt = rootPanel.GetComponent<RectTransform>();
            rRt.anchorMin = Vector2.zero;
            rRt.anchorMax = Vector2.one;
            rRt.offsetMin = Vector2.zero;
            rRt.offsetMax = Vector2.zero;

            CreateHudText(rootPanel.transform, "MISIÓN INTERRUMPIDA", new Vector2(0.5f, 0.5f), new Vector2(0f, 130f), 42, AmberMain);
            Text distTxt = CreateHudText(rootPanel.transform, "DISTANCIA: 0 m", new Vector2(0.5f, 0.5f), new Vector2(0f, 55f), 28, CreamWhite);
            Text bestTxt = CreateHudText(rootPanel.transform, "RÉCORD: 0 m", new Vector2(0.5f, 0.5f), new Vector2(0f, 15f), 24, AmberLight);

            GameOverController ctrl = goCtrlObj.AddComponent<GameOverController>();
            Text retryTxt = CreateMenuButton(rootPanel.transform, "REINTENTAR", new Vector2(0f, -65f), ctrl.OnRetryClicked);
            Text titleTxt = CreateMenuButton(rootPanel.transform, "MENÚ PRINCIPAL", new Vector2(0f, -130f), ctrl.OnTitleClicked);

            ctrl.ConfigureUI(rootPanel, distTxt, bestTxt, new[] { retryTxt, titleTxt });
            rootPanel.SetActive(false);
        }

        private static Canvas CreateScreenCanvas(string name)
        {
            GameObject obj = new GameObject(name);
            Canvas c = obj.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = obj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            obj.AddComponent<GraphicRaycaster>();
            return c;
        }

        private static void CreateEventSystem()
        {
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }

        private static void CreateGlobalLight2D()
        {
            GameObject lightObj = new GameObject("Global Light 2D");
            Light2D light = lightObj.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.intensity = 1f;
            light.color = Color.white;
        }

        private static void CreateTransparentHitArea(Transform parent, string name, Vector2 pos, Vector2 size, UnityEngine.Events.UnityAction onClick)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            Image img = obj.AddComponent<Image>();
            img.color = new Color(0f, 0f, 0f, 0f);
            Button btn = obj.AddComponent<Button>();
            UnityEventTools.AddPersistentListener(btn.onClick, onClick);
            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
        }

        private static Text CreateMenuButton(Transform parent, string label, Vector2 anchoredPos, UnityEngine.Events.UnityAction onClick)
        {
            GameObject btnObj = new GameObject($"Btn_{label}");
            btnObj.transform.SetParent(parent, false);
            Image bg = btnObj.AddComponent<Image>();
            bg.color = new Color(0f, 0f, 0f, 0.01f);
            Button btn = btnObj.AddComponent<Button>();
            UnityEventTools.AddPersistentListener(btn.onClick, onClick);

            RectTransform rt = btnObj.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(360f, 52f);
            rt.anchoredPosition = anchoredPos;

            GameObject txtObj = new GameObject("Label");
            txtObj.transform.SetParent(btnObj.transform, false);
            Text txt = txtObj.AddComponent<Text>();
            txt.text = label;
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.fontSize = 32;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = CreamWhite;

            RectTransform trt = txtObj.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;

            return txt;
        }

        private static Text CreateHudText(Transform parent, string content, Vector2 anchor, Vector2 pos, int size, Color color)
        {
            GameObject obj = new GameObject($"Text_{content}");
            obj.transform.SetParent(parent, false);
            Text txt = obj.AddComponent<Text>();
            txt.text = content;
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.fontSize = size;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = color;

            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.sizeDelta = new Vector2(960f, 70f);
            rt.anchoredPosition = pos;
            return txt;
        }

        private static Image CreateBar(Transform parent, string label, Vector2 topRightPos, Color fillColor)
        {
            GameObject root = new GameObject($"Bar_{label}");
            root.transform.SetParent(parent, false);
            Image bg = root.AddComponent<Image>();
            bg.sprite = LoadFirstSprite("Assets/Art/UI/WhitePixel.png");
            bg.color = PanelDark;

            RectTransform rt = root.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.sizeDelta = new Vector2(220f, 22f);
            rt.anchoredPosition = topRightPos;

            GameObject fillObj = new GameObject("Fill");
            fillObj.transform.SetParent(root.transform, false);
            Image fill = fillObj.AddComponent<Image>();
            fill.sprite = LoadFirstSprite("Assets/Art/UI/WhitePixel.png");
            fill.color = fillColor;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            fill.fillAmount = 1f;

            RectTransform frt = fillObj.GetComponent<RectTransform>();
            frt.anchorMin = Vector2.zero;
            frt.anchorMax = Vector2.one;
            frt.offsetMin = new Vector2(2f, 2f);
            frt.offsetMax = new Vector2(-2f, -2f);

            GameObject lblObj = new GameObject("Label");
            lblObj.transform.SetParent(root.transform, false);
            Text txt = lblObj.AddComponent<Text>();
            txt.text = label;
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.fontSize = 14;
            txt.alignment = TextAnchor.MiddleLeft;
            txt.color = CreamWhite;
            Outline outline = lblObj.AddComponent<Outline>();
            outline.effectColor = BgDark;
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            RectTransform lrt = lblObj.GetComponent<RectTransform>();
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = new Vector2(8f, 0f);
            lrt.offsetMax = Vector2.zero;

            return fill;
        }
    }
}
#endif
