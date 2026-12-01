using UnityEditor;
using UnityEngine;
using Expedition33.Combat;

namespace Expedition33.EditorTools
{
    /// <summary>
    /// Editor utilities to convert Mixamo prototype models to Humanoid and bind DoubleL
    /// In-Place combat clips with Dark Souls-style windup/snap AnimationCurves.
    /// </summary>
    public static class CombatAnimationSetupTool
    {
        private const string ModelsDir = "Assets/_Projects/Models";
        private const string CombatDataDir = "Assets/_Projects/Data/Combat";
        private const string DoubleLAnimDir = "Assets/DoubleL/Demo/Anim";

        [MenuItem("Expedition33/Animation/Convert Mixamo Models To Humanoid & Bind DoubleL Sets")]
        public static void ConvertModelsAndBindDoubleLAssets()
        {
            ConvertModelsToHumanoid();
            BindDoubleLAssets();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[CombatAnimationSetupTool] Mixamo models converted to Humanoid and DoubleL animation configs bound.");
        }

        private static void ConvertModelsToHumanoid()
        {
            string[] modelGuids = AssetDatabase.FindAssets("t:Model", new[] { ModelsDir });
            foreach (string guid in modelGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null)
                    continue;

                if (importer.animationType != ModelImporterAnimationType.Human)
                {
                    importer.animationType = ModelImporterAnimationType.Human;
                    importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                    importer.SaveAndReimport();
                }
            }
        }

        private static void BindDoubleLAssets()
        {
            var playerSet = AssetDatabase.LoadAssetAtPath<ActorAnimationSetSO>(CombatDataDir + "/Set_Player_Gustave_Humanoid.asset");
            var enemySet = AssetDatabase.LoadAssetAtPath<ActorAnimationSetSO>(CombatDataDir + "/Set_Enemy_Stalker_Humanoid.asset");
            var defenseConfig = AssetDatabase.LoadAssetAtPath<DefenseTimingConfigSO>(CombatDataDir + "/Defense_Player_Default.asset");

            var playerData = AssetDatabase.LoadAssetAtPath<CombatActorDataSO>(CombatDataDir + "/Player_Gustave.asset");
            if (playerData != null)
            {
                var soPlayer = new SerializedObject(playerData);
                if (playerSet != null) soPlayer.FindProperty("_animationSet").objectReferenceValue = playerSet;
                if (defenseConfig != null) soPlayer.FindProperty("_defenseTimingConfig").objectReferenceValue = defenseConfig;

                var basicClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(DoubleLAnimDir + "/OneHand_Up_Attack_1_InPlace.anim");
                var basicCurve = CreateDarkSoulsWindupSnapCurve(0.40f, 0.72f, 1.85f);
                WriteAttackActionProperty(
                    soPlayer.FindProperty("_basicAttackConfig"),
                    basicClip,
                    speedScale: 1.15f,
                    cueNorm: 0.22f,
                    startNorm: 0.40f,
                    impactNorm: 0.46f,
                    endNorm: 0.56f,
                    telegraph: AttackTelegraphType.Standard,
                    damage: 20,
                    curve: basicCurve,
                    lungeDistance: 0.30f
                );

                var gradClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(DoubleLAnimDir + "/OneHand_Up_Attack_3_InPlace.anim");
                var gradCurve = CreateDarkSoulsWindupSnapCurve(0.35f, 0.85f, 2.0f);
                WriteAttackActionProperty(
                    soPlayer.FindProperty("_gradientAttackConfig"),
                    gradClip,
                    speedScale: 1.25f,
                    cueNorm: 0.20f,
                    startNorm: 0.35f,
                    impactNorm: 0.48f,
                    endNorm: 0.62f,
                    telegraph: AttackTelegraphType.Standard,
                    damage: 0,
                    curve: gradCurve,
                    lungeDistance: 0.45f
                );

                soPlayer.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(playerData);
            }

            var enemyData = AssetDatabase.LoadAssetAtPath<CombatActorDataSO>(CombatDataDir + "/Enemy_Stalker.asset");
            if (enemyData != null)
            {
                var soEnemy = new SerializedObject(enemyData);
                if (enemySet != null) soEnemy.FindProperty("_animationSet").objectReferenceValue = enemySet;
                soEnemy.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(enemyData);
            }

            BindSkillConfig(CombatDataDir + "/Skill_HeavyCleave.asset", DoubleLAnimDir + "/OneHand_Up_Attack_B_1_InPlace.anim", 0.58f, 1.95f);
            BindSkillConfig(CombatDataDir + "/Skill_OverchargeCleave.asset", DoubleLAnimDir + "/OneHand_Up_Attack_B_2_InPlace.anim", 0.58f, 1.95f);
            BindSkillConfig(CombatDataDir + "/Skill_SwiftFlurry.asset", DoubleLAnimDir + "/OneHand_Up_Attack_2_InPlace.anim", 0.85f, 1.50f);

            BindEnemyPatternConfig(
                CombatDataDir + "/Attack_StalkerClaw.asset",
                DoubleLAnimDir + "/Enemy_Attack_1_InPlace.anim",
                windupSpeed: 0.62f,
                snapSpeed: 1.90f,
                cueNorm: 0.22f,
                activeStartNorm: 0.46f,
                impactNorm: 0.52f,
                activeEndNorm: 0.60f,
                telegraph: AttackTelegraphType.Standard,
                damage: 22
            );

            BindEnemyPatternConfig(
                CombatDataDir + "/Attack_GroundSweep.asset",
                DoubleLAnimDir + "/OneHand_Up_Attack_B_2_InPlace.anim",
                windupSpeed: 0.55f,
                snapSpeed: 1.75f,
                cueNorm: 0.24f,
                activeStartNorm: 0.48f,
                impactNorm: 0.55f,
                activeEndNorm: 0.64f,
                telegraph: AttackTelegraphType.GroundSweep,
                damage: 26
            );
        }

        private static void BindSkillConfig(string skillPath, string clipPath, float windupSpeed, float snapSpeed)
        {
            var skill = AssetDatabase.LoadAssetAtPath<SkillDefinitionSO>(skillPath);
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if (skill == null || clip == null)
                return;

            var so = new SerializedObject(skill);
            WriteAttackActionProperty(
                so.FindProperty("_actionConfig"),
                clip,
                speedScale: 1.15f,
                cueNorm: 0.22f,
                startNorm: 0.42f,
                impactNorm: 0.50f,
                endNorm: 0.60f,
                telegraph: AttackTelegraphType.Standard,
                damage: 0,
                curve: CreateDarkSoulsWindupSnapCurve(0.42f, windupSpeed, snapSpeed),
                lungeDistance: 0.35f
            );
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(skill);
        }

        private static void BindEnemyPatternConfig(
            string patternPath,
            string clipPath,
            float windupSpeed,
            float snapSpeed,
            float cueNorm,
            float activeStartNorm,
            float impactNorm,
            float activeEndNorm,
            AttackTelegraphType telegraph,
            int damage)
        {
            var pattern = AssetDatabase.LoadAssetAtPath<EnemyAttackPatternSO>(patternPath);
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if (pattern == null || clip == null)
                return;

            var so = new SerializedObject(pattern);
            WriteAttackActionProperty(
                so.FindProperty("_actionConfig"),
                clip,
                speedScale: 1.0f,
                cueNorm: cueNorm,
                startNorm: activeStartNorm,
                impactNorm: impactNorm,
                endNorm: activeEndNorm,
                telegraph: telegraph,
                damage: damage,
                curve: CreateDarkSoulsWindupSnapCurve(activeStartNorm, windupSpeed, snapSpeed),
                lungeDistance: 0.40f
            );
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pattern);
        }

        private static AnimationCurve CreateDarkSoulsWindupSnapCurve(float snapStartNorm, float windupSpeed, float snapSpeed)
        {
            float preSnap = Mathf.Max(0.05f, snapStartNorm - 0.04f);
            float postSnap = Mathf.Min(0.95f, snapStartNorm + 0.16f);
            return new AnimationCurve(
                new Keyframe(0f, windupSpeed),
                new Keyframe(preSnap, windupSpeed * 0.85f),
                new Keyframe(snapStartNorm, snapSpeed),
                new Keyframe(postSnap, snapSpeed * 0.9f),
                new Keyframe(1f, 0.85f)
            );
        }

        private static void WriteAttackActionProperty(
            SerializedProperty prop,
            AnimationClip clip,
            float speedScale,
            float cueNorm,
            float startNorm,
            float impactNorm,
            float endNorm,
            AttackTelegraphType telegraph,
            int damage,
            AnimationCurve curve,
            float lungeDistance)
        {
            if (prop == null)
                return;

            prop.FindPropertyRelative("_clip").objectReferenceValue = clip;
            prop.FindPropertyRelative("_fallbackDuration").floatValue = clip != null ? clip.length : 1.15f;
            prop.FindPropertyRelative("_speedScale").floatValue = speedScale;
            prop.FindPropertyRelative("_playbackSpeedCurve").animationCurveValue = curve;
            prop.FindPropertyRelative("_startNormalizedTime").floatValue = 0f;
            prop.FindPropertyRelative("_endNormalizedTime").floatValue = 1f;
            prop.FindPropertyRelative("_crossFadeDuration").floatValue = 0.08f;
            prop.FindPropertyRelative("_useApproach").boolValue = true;
            prop.FindPropertyRelative("_approachDuration").floatValue = 0.38f;
            prop.FindPropertyRelative("_stopDistance").floatValue = 1.65f;
            prop.FindPropertyRelative("_lungeDistance").floatValue = lungeDistance;
            prop.FindPropertyRelative("_lungeCurve").animationCurveValue = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
            prop.FindPropertyRelative("_returnDuration").floatValue = 0.38f;

            var strikesProp = prop.FindPropertyRelative("_strikes");
            strikesProp.arraySize = 1;
            var strike = strikesProp.GetArrayElementAtIndex(0);
            strike.FindPropertyRelative("_telegraphCueNormalized").floatValue = cueNorm;
            strike.FindPropertyRelative("_activeStartNormalized").floatValue = startNorm;
            strike.FindPropertyRelative("_impactNormalized").floatValue = impactNorm;
            strike.FindPropertyRelative("_activeEndNormalized").floatValue = endNorm;
            strike.FindPropertyRelative("_damage").intValue = damage;
            strike.FindPropertyRelative("_damageFraction").floatValue = 1f;
            strike.FindPropertyRelative("_telegraphType").enumValueIndex = (int)telegraph;
            strike.FindPropertyRelative("_parryHalfWindow").floatValue = 0.08f;
            strike.FindPropertyRelative("_dodgeHalfWindow").floatValue = 0.16f;
            strike.FindPropertyRelative("_jumpHalfWindow").floatValue = 0.18f;
            strike.FindPropertyRelative("_telegraphColor").colorValue = StrikePhaseData.GetDefaultTelegraphColor(telegraph);
            strike.FindPropertyRelative("_cameraShakeMultiplier").floatValue = 1.0f;
        }
    }
}
