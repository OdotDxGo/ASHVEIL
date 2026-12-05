using UnityEngine;

namespace ForgottenKhan
{
    [DefaultExecutionOrder(20)]
    [RequireComponent(typeof(MeshFilter),typeof(MeshRenderer))]
    public sealed class TutorialMagician : MonoBehaviour
    {
        private enum Move { Hidden, Arrival, Attack, Recovery, Defeated }
        private const int RequiredReturns=1;
        private const float RecoverySeconds=2f;
        private const float ReleaseAfter=1.55f;
        private const float Range=14.5f;
        private const float ShotSpeed=8.75f;

        [SerializeField] private TextAsset data;
        [SerializeField] private AssassinCombat player;
        [SerializeField] private Material flame;
        private VertexMotionMesh playback;
        private MeshRenderer art;
        private AssassinSurvival survival;
        private Move move;
        private float moveStarted;
        private bool released;
        private int returnedHits;
        private GameObject fireball;
        private Vector3 heading;
        private Vector3 lockedTarget;
        private float expiresAt;
        private bool reflected;

        public bool Defeated => move==Move.Defeated;

        // The imported model faces local -Z.
        private Vector3 CastingForward => -transform.forward;
        private Vector3 CasterChest => transform.position+Vector3.up*1.28f;
        private Vector3 PlayerChest => player.Aim.position-Vector3.up*.2f;

        public void Configure(TextAsset source,AssassinCombat combat,Material blueFire)
        {
            data=source;
            player=combat;
            flame=blueFire;
        }

        private void Start()
        {
            survival=player.GetComponent<AssassinSurvival>();
            art=GetComponent<MeshRenderer>();
            art.enabled=false;
            player.ConfigureTutorialMagician(this);
            player.Overlay?.Track(transform, 2.3f, () => art && art.enabled ? "Dark Magician" : null);
        }

        private void Update()
        {
            if(survival.ResolvingDeath || Time.timeScale<=0 || Cursor.lockState!=CursorLockMode.Locked)return;
            AdvanceEncounter();
        }

        private void AdvanceEncounter()
        {
            if(move==Move.Hidden)
            {
                if(player.Target.Health>0 || (player.Dungeon && (!player.Dungeon.Completed || player.Dungeon.Inside)))return;
                playback??=new VertexMotionMesh(data,"Dark Magician source animation");
                GetComponent<MeshFilter>().sharedMesh=playback.Mesh;
                art.enabled=true;
                FacePlayer();
                StartMove(Move.Arrival,0);
                GameJamPolish.For(player)?.Title("Тёмный маг", "Отрази его собственную магию");
            }

            if(move==Move.Defeated)return;
            AdvanceFireball(Time.deltaTime);
            if(move==Move.Defeated)return;

            float elapsed=Time.time-moveStarted;
            switch(move)
            {
                case Move.Arrival:
                    playback.SetPose(0,elapsed/playback.Duration(0));
                    if(elapsed>=playback.Duration(0))
                    {
                        if(CanShoot())BeginAttack();
                        else StartMove(Move.Recovery,1);
                    }
                    break;
                case Move.Attack:
                    playback.SetPose(3,elapsed/playback.Duration(3));
                    if(!released && elapsed>=ReleaseAfter)
                    {
                        released=true;
                        if(CanShoot())LaunchFireball();
                    }
                    if(elapsed>=playback.Duration(3))StartMove(Move.Recovery,1);
                    break;
                case Move.Recovery:
                    playback.SetPose(1,elapsed/RecoverySeconds);
                    if(elapsed>.35f)FacePlayer(false);
                    if(elapsed>=RecoverySeconds && !fireball && CanShoot())
                        BeginAttack();
                    break;
            }
        }

        private void BeginAttack()
        {
            FacePlayer();
            lockedTarget=PlayerChest;
            released=false;
            StartMove(Move.Attack,3);
        }

        private void StartMove(Move next,int clip)
        {
            move=next;
            moveStarted=Time.time;
            playback.SetPose(clip,0);
        }

        private bool CanShoot()
        {
            Vector3 target=PlayerChest;
            Vector3 offset=target-CasterChest;
            return offset.sqrMagnitude<Range*Range && player.transform.position.z<51f
                && !Blocked(CasterChest,target);
        }

        private void FacePlayer(bool immediate=true)
        {
            Vector3 toward=Vector3.ProjectOnPlane(PlayerChest-transform.position,Vector3.up);
            if(toward.sqrMagnitude>.001f)
            {
                Quaternion goal=Quaternion.LookRotation(-toward);
                transform.rotation=immediate?goal:Quaternion.RotateTowards(transform.rotation,goal,110f*Time.deltaTime);
            }
        }

        private bool Blocked(Vector3 from,Vector3 to) =>
            Physics.Linecast(from,to,out var hit,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
            && !hit.transform.IsChildOf(player.transform);

        private void LaunchFireball()
        {
            GameJamPolish.For(player)?.EnemyCast(transform.position);
            fireball=new GameObject("Dark Magician blue fireball");
            fireball.transform.SetParent(transform,true);
            fireball.transform.position=CasterChest+CastingForward*.6f;
            heading=(lockedTarget-fireball.transform.position).normalized;
            reflected=false;
            expiresAt=Time.time+4f;
            fireball.AddComponent<FoundryFireballVisual>().Configure(flame,heading,.54f,true,false);
        }

        private void AdvanceFireball(float deltaTime)
        {
            if(!fireball)return;
            Vector3 from=fireball.transform.position;
            Vector3 target=reflected?CasterChest:PlayerChest;
            Vector3 next=from+heading*(reflected?17f:ShotSpeed)*deltaTime;
            Vector3 segment=next-from;
            float reach=segment.sqrMagnitude>.000001f
                ? Mathf.Clamp01(Vector3.Dot(target-from,segment)/segment.sqrMagnitude):0f;
            Vector3 nearest=from+segment*reach;
            bool reachesTarget=(nearest-target).sqrMagnitude<.52f*.52f;
            if(Time.time>=expiresAt || Blocked(from,reachesTarget?nearest:next))
            {
                ClearFireball();
                return;
            }

            if(reachesTarget)
            {
                if(reflected)
                {
                    ClearFireball();
                    returnedHits++;
                    if (returnedHits < RequiredReturns) EnemyHitReaction.Play(transform, 15);
                    player.ConfirmEnemyHit(1);
                    if(returnedHits==RequiredReturns)
                    {
                        move=Move.Defeated;
                        GameJamPolish.For(player)?.Victory("Тёмный маг");
                        art.enabled=false;
                        player.DropSoul(transform.position,20);
                    }
                    return;
                }

                if(player.TryReflectFireball(heading))
                {
                    reflected=true;
                    heading=(CasterChest-nearest).normalized;
                    fireball.transform.position=nearest;
                    fireball.GetComponent<FoundryFireballVisual>().Redirect(heading);
                    expiresAt=Time.time+4f;
                    return;
                }

                if(player.CanReceiveProjectile)player.ReceiveDragonHit(13,from-heading,"Фаербол мага");
                ClearFireball();
                return;
            }
            fireball.transform.position=next;
        }

        private void ClearFireball()
        {
            if(fireball)Destroy(fireball);
            fireball=null;
        }

        public void ResetEncounter()
        {
            ClearFireball();
            returnedHits=0;
            released=false;
            move=Move.Hidden;
            if(art)art.enabled=false;
        }

        private void OnDestroy()
        {
            if(playback!=null)Destroy(playback.Mesh);
        }
    }
}
