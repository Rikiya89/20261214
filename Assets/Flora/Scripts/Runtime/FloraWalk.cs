using UnityEngine;
using UnityEngine.InputSystem;

namespace Flora
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class FloraWalk : MonoBehaviour
    {
        public Transform eye;
        [Range(1,8)] public float walkSpeed=3.8f;
        [Range(.01f,.5f)] public float lookSensitivity=.14f;
        public bool gallery=true;
        [Header("Resonance Core / arrival")]
        public float arrivalZ=40f;
        [Range(0,50)] public float arrivalTilt=25f;
        CharacterController motor;
        float pitch, heading, fall;
        Vector3 home;

        void Awake()
        {
            motor=GetComponent<CharacterController>();
            home=transform.localPosition;
        }

        public void Visit(int index)
        {
            if(index<0 || index>4 || (!gallery && index!=0)) return;
            var place=home;
            if(index!=0) place.z=index==1?8f:index==2?22f:index==3?arrivalZ:65f;
            motor.enabled=false;
            transform.localPosition=place;
            motor.enabled=true;
            fall=heading=0;
            pitch=index==3?-arrivalTilt:index==2?-12f:0;
            Orient();
        }

        void Orient()
        {
            transform.localRotation=Quaternion.Euler(0,heading,0);
            eye.localRotation=Quaternion.Euler(pitch,0,0);
        }

        // Opt-in gallery framing. Keep the listener and player together.
        Camera shot;
        FloraAudioManager audioManager;
        Vector3 savedPosition;
        float savedPitch,savedHeading,savedFall,savedFov,elapsed;
        static readonly int Beat=Shader.PropertyToID("_AudioBeat");

        public void ToggleCapture()
        {
            if(shot){EndCapture();return;}
            var iris=FindAnyObjectByType<FloraIris>();
            if(!gallery||!iris||!iris.galleryCamera||iris.galleryCamera.transform!=eye||!iris.manager)return;
            shot=iris.galleryCamera;
            audioManager=iris.manager;
            savedPosition=transform.localPosition;
            savedPitch=pitch;savedHeading=heading;savedFall=fall;savedFov=shot.fieldOfView;
            elapsed=0;
            Visit(3);
            shot.fieldOfView=76;
            motor.enabled=false;
        }

        void OnDisable(){EndCapture();}
        void EndCapture()
        {
            if(!shot)return;
            shot.fieldOfView=savedFov;
            shot=null;
            transform.localPosition=savedPosition;
            pitch=savedPitch;heading=savedHeading;fall=savedFall;
            Orient();
            motor.enabled=true;
        }

        public void FrameCapture(float seconds,bool move)
        {
            if(!shot)return;
            float push=.5f-.5f*Mathf.Cos(seconds*Mathf.PI/8);
            float beat=move&&audioManager.shockwaves?Mathf.Clamp01(Shader.GetGlobalFloat(Beat)*audioManager.reactionIntensity):0;
            shot.fieldOfView=76-18*push-.55f*beat;
            heading=4*push;
            Orient();
        }

        void Update()
        {
            var k=Keyboard.current;
            if(k!=null&&k.cKey.wasPressedThisFrame){ToggleCapture();return;}
            if(shot)
            {
                if(!audioManager||k!=null&&k.escapeKey.wasPressedThisFrame){EndCapture();return;}
                bool move=!audioManager.reduceMotion&&audioManager.quality>0;
                if(move)elapsed+=Time.deltaTime*audioManager.animationSpeed;
                FrameCapture(elapsed,move);
                return;
            }
            var m=Mouse.current;
            var axis=Vector2.zero;
            if(k!=null)
            {
                if(k.digit1Key.wasPressedThisFrame || k.homeKey.wasPressedThisFrame) Visit(0);
                if(k.digit2Key.wasPressedThisFrame) Visit(1);
                if(k.digit3Key.wasPressedThisFrame) Visit(2);
                if(k.digit4Key.wasPressedThisFrame) Visit(3);
                if(k.digit5Key.wasPressedThisFrame) Visit(4);
                if(k.aKey.isPressed || k.leftArrowKey.isPressed) axis.x--;
                if(k.dKey.isPressed || k.rightArrowKey.isPressed) axis.x++;
                if(k.wKey.isPressed || k.upArrowKey.isPressed) axis.y++;
                if(k.sKey.isPressed || k.downArrowKey.isPressed) axis.y--;
            }
            if(m!=null && m.rightButton.isPressed)
            {
                Vector2 delta=m.delta.ReadValue()*lookSensitivity;
                heading+=delta.x;
                pitch=Mathf.Clamp(pitch-delta.y,-85,85);
                Orient();
            }
            float dt=Mathf.Min(Time.deltaTime,.06f);
            fall=motor.isGrounded?-2:Mathf.Max(fall-18*dt,-20);
            float speed=k!=null && k.shiftKey.isPressed ? walkSpeed*1.7f : walkSpeed;
            var step=transform.TransformDirection(new Vector3(axis.x,0,axis.y).normalized)*speed;
            motor.Move((step+Vector3.up*fall)*(dt*transform.lossyScale.x));
            if(transform.localPosition.y < -2) Visit(0);
        }
    }
}
