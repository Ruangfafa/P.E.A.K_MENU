using System.Collections;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using P.E.A.K_MENU.UI.Pages;
namespace P.E.A.K_MENU.Features.Teleport;
internal static class KickRecovery
{
    private static int _recoveryGeneration;
    private const string Key = "peakmenu.kickRecovery.v1";
    internal static void Update() { if (PhotonNetwork.InRoom && !(PhotonNetwork.LocalPlayer.CustomProperties[Key] is bool)) PhotonNetwork.LocalPlayer.SetCustomProperties(new ExitGames.Client.Photon.Hashtable { [Key] = true }); }
    internal static void Send(Character target)
    {
        if (!KickPage.Enabled || !KickPage.Drowsy.Value || target == null || target.photonView.Owner == null || !(target.photonView.Owner.CustomProperties[Key] is bool supported) || !supported) return;
        PhotonNetwork.RaiseEvent(195, new object[] { Key, target.photonView.ViewID }, new RaiseEventOptions { TargetActors = new[] { target.photonView.OwnerActorNr } }, SendOptions.SendReliable);
    }
    internal static void Receive(EventData ev)
    {
        if (ev.Code != 195 || !(ev.CustomData is object[] data) || data.Length != 2 || !(data[0] is string key) || key != Key || !(data[1] is int id)) return;
        var target = Character.localCharacter;
        if (target == null || target.photonView.ViewID != id || PhotonNetwork.CurrentRoom?.GetPlayer(ev.Sender) == null) return;
        target.StartCoroutine(Recover(target, ++_recoveryGeneration));
    }
    private static IEnumerator Recover(Character target, int generation)
    {
        // Drowsiness does not remove other statuses in the native game.
        // Execute on the victim's owner so normal status replication is retained.
        foreach (CharacterAfflictions.STATUSTYPE status in System.Enum.GetValues(typeof(CharacterAfflictions.STATUSTYPE)))
        {
            if (status == CharacterAfflictions.STATUSTYPE.Drowsy || status == CharacterAfflictions.STATUSTYPE.Weight) continue;
            float amount = target.refs.afflictions.GetCurrentStatus(status);
            if (amount > 0f) target.refs.afflictions.SubtractStatus(status, amount);
        }
        BlowDart.BlowDartService.ApplyStatus(target, CharacterAfflictions.STATUSTYPE.Drowsy, 2f);
        yield return new WaitForSeconds(3f);
        while (target != null && target.IsLocal && generation == _recoveryGeneration)
        {
            var afflictions = target.refs.afflictions;
            float remaining = afflictions.GetCurrentStatus(CharacterAfflictions.STATUSTYPE.Drowsy);
            if (remaining <= 0f) yield break;
            if (remaining <= 0.05f)
            {
                afflictions.SetStatus(CharacterAfflictions.STATUSTYPE.Drowsy, 0f);
                yield break;
            }
            afflictions.SubtractStatus(CharacterAfflictions.STATUSTYPE.Drowsy, 0.05f);
            yield return new WaitForSeconds(0.15f);
        }
    }
}
