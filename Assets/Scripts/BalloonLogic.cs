using UnityEngine;

public class BalloonLogic : MonoBehaviour
{
    public PlayerStatus PS;
    public MobileFPS FPS;
    public Transform temporaryParentPlayerBalloon;
    public Transform exteriorPositionTeleport;
    public GameObject deterioratedBalloon;
    public Transform playerStuff;
    public GameObject flameThrowerTop;
    public GameObject gasSFX;
    public GameObject valveGas;
    public bool valveGasOn;
    public bool insideBalloon;
    public BoxCollider fieryCollision;
    public GameObject fireGas;
    public GameObject propaneTank;
    public SkinnedMeshRenderer b1;
    public SkinnedMeshRenderer b2;
    public int blendInt;
    public float inflateSpeedBalloon = 35f;
    public float timerInflateOff;
    public GameObject ballonPart1;
    public GameObject ballonPart2;
    public bool floating;
    public Escapes E;
    public AI_Granny AI1;
    public AI_Grandpa AI2;

    private float _inflateProgress;

    private void Update()
    {
        if (valveGasOn && !floating)
        {
            if (flameThrowerTop != null && !flameThrowerTop.activeSelf) flameThrowerTop.SetActive(true);
            if (gasSFX != null && !gasSFX.activeSelf) gasSFX.SetActive(true);
            if (fireGas != null && !fireGas.activeSelf) fireGas.SetActive(true);

            _inflateProgress = Mathf.MoveTowards(_inflateProgress, 100f, Time.deltaTime * inflateSpeedBalloon);
            if (b1 != null && b1.sharedMesh != null && b1.sharedMesh.blendShapeCount > blendInt)
                b1.SetBlendShapeWeight(blendInt, _inflateProgress);
            if (b2 != null && b2.sharedMesh != null && b2.sharedMesh.blendShapeCount > blendInt)
                b2.SetBlendShapeWeight(blendInt, _inflateProgress);

            if (_inflateProgress >= 100f && insideBalloon)
            {
                floating = true;
                E?.EscapeBalloon();
            }
        }
    }

    public void BalloonContainPlayer()
    {
        insideBalloon = true;
        if (playerStuff != null && temporaryParentPlayerBalloon != null)
            playerStuff.SetParent(temporaryParentPlayerBalloon);
    }

    public void EnterHotAirBalloon()
    {
        if (E == null || E.ERC == null || !E.ERC.ballonAvailable) return;
        valveGasOn = true;
        BalloonContainPlayer();
        if (deterioratedBalloon != null) deterioratedBalloon.SetActive(false);
        if (ballonPart1 != null) ballonPart1.SetActive(true);
        if (ballonPart2 != null) ballonPart2.SetActive(true);
    }

    public void TryPlaceFromInventory(Inventory inv, PickRay pickRay)
    {
        if (inv == null || E == null || E.ERC == null) return;
        if (inv.IsHolding("BalloonPack1") || inv.IsHolding("BalloonPack2") || inv.IsHolding("BalloonPack3"))
        {
            inv.ConsumeHeldItem();
            E.ERC.SetMaxBalloon();
            if (deterioratedBalloon != null) deterioratedBalloon.SetActive(false);
            if (ballonPart1 != null) ballonPart1.SetActive(true);
            if (ballonPart2 != null) ballonPart2.SetActive(true);
        }
        else if (inv.IsHolding("Valve"))
        {
            inv.ConsumeHeldItem();
            E.ERC.PutValveOn();
            if (valveGas != null) valveGas.SetActive(true);
        }
        else if (inv.IsHolding("PropaneTank"))
        {
            inv.ConsumeHeldItem();
            if (propaneTank != null) propaneTank.SetActive(true);
        }
        else
        {
            pickRay?.TimedTextInitiate("I need more parts assembled before I turn on the gas");
        }
    }
}
