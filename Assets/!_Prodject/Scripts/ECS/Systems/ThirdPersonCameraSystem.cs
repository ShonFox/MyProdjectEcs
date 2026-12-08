// Systems/ThirdPersonCameraSystem.cs
using Unity.Collections;
using Unity.Entities;
using UnityEngine;

/// <summary>
/// Follow-камера третьего лица: стоит за спиной персонажа и смотрит на него.
/// Если цель умерла (Transform уничтожен) — камера замирает на месте
/// и НЕ выдаёт MissingReferenceException. Когда цель вернётся
/// (respawn), камера снова начнёт следить.
/// </summary>
public class ThirdPersonCameraSystem : ComponentSystem
{
    private EntityQuery _lookQuery;

    private float _smoothYaw;
    private bool _isInitialized;

    protected override void OnCreate()
    {
        _lookQuery = GetEntityQuery(
            ComponentType.ReadOnly<LookData>(),
            ComponentType.ReadOnly<Transform>());
    }

    protected override void OnUpdate()
    {
        var camera = Camera.main;
        if (camera == null) return;

        var entities = _lookQuery.ToEntityArray(Allocator.TempJob);

        if (entities.Length == 0)
        {
            entities.Dispose();
            return;
        }

        var lookData = _lookQuery.ToComponentDataArray<LookData>(Allocator.TempJob);
        var transforms = _lookQuery.ToComponentArray<Transform>();

        // ИГРОК УМЕР? Transform уничтоженного объекта превращается в null.
        // Камера замирает там, где застала смерть
        var transform = transforms[0];
        if (transform == null)
        {
            entities.Dispose();
            lookData.Dispose();
            return;
        }

        var look = lookData[0];

        float characterYaw = transform.eulerAngles.y;

        if (!_isInitialized)
        {
            _smoothYaw = characterYaw;
            _isInitialized = true;
        }

        _smoothYaw = Mathf.LerpAngle(
            _smoothYaw, characterYaw, look.FollowSpeed * Time.DeltaTime);

        Vector3 focusPoint = transform.position + Vector3.up * look.Height;

        Vector3 offset = Quaternion.Euler(0f, _smoothYaw, 0f)
                         * Vector3.back * look.Distance
                         + Vector3.up * look.Elevation;

        camera.transform.position = focusPoint + offset;
        camera.transform.rotation = Quaternion.LookRotation(
            focusPoint - camera.transform.position);

        entities.Dispose();
        lookData.Dispose();
    }
}
