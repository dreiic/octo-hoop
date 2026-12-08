using UnityEngine;

namespace OctoHook
{
    [DefaultExecutionOrder(-50)]
    public sealed class MovingLadle : MonoBehaviour
    {
public Rigidbody2D body;
        public float swing = 13;
        public float frequency = .48f;
        float age;
        float tug;

        public bool ManualSimulation { get; set; }
        public void SetPhase(float phase) { age = phase; tug = 0; }
        public void Tug() => tug = 1;

        void FixedUpdate()
        {
            if (!ManualSimulation) PhysicsStep(Time.fixedDeltaTime);
        }
        public void PhysicsStep(float dt)
        {
            age += dt;
            tug = Mathf.MoveTowards(tug, 0, dt * 1.65f);
            body.MoveRotation(Mathf.Sin(age * frequency * 2 * Mathf.PI) * swing +
                Mathf.Sin((1 - tug) * 8) * tug * 5.5f);
        }
}
}
