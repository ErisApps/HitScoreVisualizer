using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace HitScoreVisualizer.HarmonyPatches;

[HarmonyPatch(typeof(GameplayCoreInstaller), nameof(GameplayCoreInstaller.InstallBindings))]
internal class PersistentScoreEffectPatch
{
	private static readonly MethodInfo GetZenMode = AccessTools.PropertyGetter(typeof(GameplayModifiers), nameof(GameplayModifiers.zenMode));
	private static readonly MethodInfo GetNoTextsAndHuds = AccessTools.PropertyGetter(typeof(PlayerSpecificSettings), nameof(PlayerSpecificSettings.noTextsAndHuds));

	/*
	 * Changes:
	 *	- if (!playerSpecificSettings.noTextsAndHuds && !gameplayModifiers.zenMode)
	 *	+ if (!gameplayModifiers.zenMode && (!playerSpecificSettings.noTextsAndHuds || overrideNoTextsAndHuds))
	 *	  {
	 * 	  	  Container.Bind<NoteCutScoreSpawner>().FromComponentInNewPrefab(_noteCutScoreSpawnerPrefab).AsSingle().NonLazy();
	 *	  }
	 *
	 * Description: Binds the NoteCutScoreSpawner when "No Texts And Huds" is enabled, and the "Override No Texts And Huds"
	 * setting in HitScoreVisualizer is enabled
	 */

	public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions) => new CodeMatcher(instructions)
		.MatchStartForward( // we want to remove...
			new CodeMatch(), // not this (ldloc)
			new CodeMatch(OpCodes.Callvirt, GetNoTextsAndHuds), // this
			new CodeMatch(), // this (brtrue)
			new CodeMatch(), // not this (ldloc)
			new CodeMatch(OpCodes.Callvirt, GetZenMode), // this
			new CodeMatch(OpCodes.Brtrue) // not this (need to preserve the operand)
		)
		.ThrowIfInvalid("Couldn't find match for if (!playerSpecificSettings.noTextsAndHuds && !gameplayModifiers.zenMode)")
		.Advance(1)
		.RemoveInstruction()
		.RemoveInstruction()
		.Advance(1)
		.RemoveInstruction()
		.InsertAndAdvance(new List<CodeInstruction>
		{
			Transpilers.EmitDelegate<Func<PlayerSpecificSettings, GameplayModifiers, bool>>(
				((playerSpecificSettings, gameplayModifiers) =>
					!gameplayModifiers.zenMode && (!playerSpecificSettings.noTextsAndHuds || Plugin.Config.OverrideNoTextsAndHuds)))
		})
		// replace the "Brtrue" with "Brfalse" because we're using a single bool check instead of &&
		.SetOpcodeAndAdvance(OpCodes.Brfalse)
		.InstructionEnumeration();
}