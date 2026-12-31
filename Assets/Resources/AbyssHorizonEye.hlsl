// Original analytic sky eye. No textures, lights, geometry, or camera-buffer access.
// Only pixels within the existing eclipse's angular cap evaluate iris/corona detail.
#ifndef EMBER_SKY_EYE_INCLUDED
#define EMBER_SKY_EYE_INCLUDED
float3 EmberSkyEye(float3 d,float3 center,float radius,float3 gold,float intensity,float clock)
{
    if(dot(d,center)<.965 || d.y<.075)return float3(0,0,0);
    float3 right=normalize(cross(float3(0,1,0),center));
    float3 up=cross(center,right);
    float2 q=float2(dot(d,right),dot(d,up))/radius;
    float r=length(q);
    if(r>1.24)return float3(0,0,0);
    float threat=saturate(_EyePose.z);
    float time=clock*saturate(_SkyMotion);
    float pulse=1+.035*sin(time*.65)*saturate(_SkyMotion);
    float profile=.5+.5*sin(q.x*19+q.y*23+time*.13);
    // One procedural value-noise octave on desktop only; no extra mobile sampler.
    if(_EyePose.w>.5)profile=lerp(profile,noise(q*17+float2(time*.08,-time*.045)),.68);
    float edge=abs(r-1+(.5-profile)*.027);
    float corona=exp2(-edge*34);
    float diskEdge=(1-smoothstep(.94,1.015,r));
    float fresnel=1-sqrt(saturate(1-r*r));
    fresnel=fresnel*fresnel*fresnel*diskEdge;
    float3 color=lerp(gold,float3(.92,.10,.045),threat*.56);
    float3 coronaLight=color*(corona*(.54+.34*profile)+fresnel*.23)*pulse;

    // Pupil tracks world-position rather than camera orientation. Reduced
    // motion zeros the gaze vector; silhouette and threat tint remain readable.
    float2 gaze=clamp(_EyePose.xy,-.18,.18);
    float2 eye=q-gaze;
    float eyeRadius=length(eye);
    float aperture=.092+.050*(1-threat);
    float pupilDistance=length(float2(eye.x/aperture,eye.y/.51));
    float pupil=1-smoothstep(.90,1.07,pupilDistance);
    float lid=1-smoothstep(.52,.77,abs(q.y)+q.x*q.x*.23);
    float iris=(1-smoothstep(.64,.74,eyeRadius))*lid*(1-pupil);
    // Cheap directional fibres instead of atan2/per-pixel multi-octave turbulence.
    float fibre=.5+.5*sin(eye.x/max(.10,eyeRadius)*33+eye.y/max(.10,eyeRadius)*27+eyeRadius*17+time*.14);
    float irisProfile=(.18+.34*fibre)*(.65+.35*profile);
    float3 irisTint=lerp(color,float3(.45,.065,.09),threat*.34);
    float3 inside=irisTint*iris*irisProfile*.49;
    float glint=(1-smoothstep(.025,.055,length(eye-float2(-.18,.22))))*iris;
    inside+=float3(.45,.26,.12)*glint*.13;
    return (coronaLight+inside)*intensity*smoothstep(.075,.19,d.y);
}
#endif
