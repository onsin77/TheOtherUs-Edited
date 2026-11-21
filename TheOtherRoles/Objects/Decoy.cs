namespace TheOtherRoles.Objects;

public class Decoy : NetworkCustomObject
{
    static Decoy()
    {
        Register<Decoy>((pos, payload) =>
        {
            if (OwnerFrom(payload) is not { } owner) return null;
            var decoy = new Decoy(owner, pos);
            Marionette.decoy = decoy;
            return decoy;
        });
    }

    public float elapsedTime;

    public readonly bool Permanent;
    public readonly bool ResetPlaceAfterMeeting;
    public readonly float Duration;
    private readonly float delayedDisplay;

    public static Sprite decoySprite = new ResourceSprite("Decoy.png", 150f);

    public Decoy(PlayerControl player, Vector3 pos) : base(player)
    {
        Permanent = CustomOptionHolder.marionetteDecoyPermanent.GetBool();
        ResetPlaceAfterMeeting = CustomOptionHolder.marionetteResetPlaceAfterMeeting.GetBool();
        Duration = CustomOptionHolder.marionetteDecoyDuration.GetFloat();
        delayedDisplay = CustomOptionHolder.marionetteDecoyDelayedDisplay.GetFloat();

        GameObject.name = "Decoy " + Id;
        GameObject.SetActive(false);
        GameObject.transform.position = pos;
        Renderer.sprite = decoySprite;
        Renderer.color = Color.white * new Vector4(1, 1, 1, 0.66f);
        elapsedTime = 0f;

        _ = new LateTask(() =>
        {
            if (GameObject == null) return;
            IsActive = true;
            Renderer.color = Color.white;
        }, delayedDisplay);

    }

    public override void OnDestroy()
    {
        if (Marionette.decoy == this) Marionette.decoy = null;

        if (Owner.AmOwner && !Marionette.MonitoringCanMove)
        {
            if (HudManager.Instance.PlayerCam == Behaviour)
            {
                Owner.moveable = true;
            }
        }
        base.OnDestroy();
    }

    public override void Update()
    {
        if (!InMeeting)
        {
            elapsedTime += Time.deltaTime;
            if (!Permanent && elapsedTime >= Duration)
            {
                RPCProcedure.DecoyDestroy(Owner, NetworkId);
                return;
            }
        }

        if (InMeeting)
        {
            if (!Permanent) RPCProcedure.DecoyDestroy(Owner, NetworkId);
            else GameObject.SetActive(false);
            return;
        }

        var canSee = PlayerControl.LocalPlayer == Marionette.Player || CanSeeGhostInfo
                  || (IsActive && ((Marionette.ShowDecoy == 2 && PlayerControl.LocalPlayer.IsImpostor())
                               || Marionette.ShowDecoy == 3));

        GameObject.SetActive(canSee);
    }
}
