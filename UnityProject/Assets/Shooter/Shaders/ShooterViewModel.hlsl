#ifndef SHOOTER_VIEW_MODEL_INCLUDED
#define SHOOTER_VIEW_MODEL_INCLUDED

// ADR-142: view-model projection. Renderers flagged with bit 30 of the renderer user value (the first-person arms and
// weapon) are drawn with a view-space "dolly zoom": x and y scale by k and the point moves dz further away, so parts at
// the pivot depth keep the reference framing at any world FOV while near parts (the forearms at the lens) shrink.
// Depth: ndc = (near + dz) / (depth + dz). It is linear in clip space, so the near plane clips exactly where the
// unmoved geometry crosses it (a stock passing the eye is cut, never pulled into view), and it pulls the view model
// toward the lens in the depth buffer, so walls in front of the player no longer cut through the gun.
// _ShooterViewModel: x = k (<= 0 is the identity), y = dz (metres). Set by ViewModelProjection.
float4 _ShooterViewModel;

bool ShooterIsViewModel() { return (unity_RendererUserValue & 0x40000000u) != 0u; }

float4 ShooterViewModelClip(float3 positionWS, float4 positionCS)
{
    if (!ShooterIsViewModel() || _ShooterViewModel.x <= 0.0) return positionCS;
    float3 view = TransformWorldToView(positionWS);
    float3 moved = float3(view.xy * _ShooterViewModel.x, view.z - _ShooterViewModel.y);
    float4 clip = TransformWViewToHClip(moved);
    float nearPlane = _ProjectionParams.y + _ShooterViewModel.y;
    #if UNITY_REVERSED_Z
    clip.z = nearPlane;                    // ndc 1 at the near plane, toward 0 with distance
    #else
    clip.z = clip.w - 2.0 * nearPlane;     // ndc -1 at the near plane, toward 1 with distance
    #endif
    return clip;
}

#endif
