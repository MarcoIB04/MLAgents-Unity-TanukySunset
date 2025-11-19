using System.Data;
//using KartGame.KartSystems;
using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Sensors;
using UnityEngine;

public class TanukiAgent : Agent {

    //[SerializeField] private Transform sensores;
    private float giro = 0.0f;
    private float speedUp = 0.0f;
    
    
    private Vector3 initialPosition;
    private Quaternion initialRotation;
    bool drift = false;

    float tiempoVida = 0.0f;
    Rigidbody rb;

    LongBoardControls LongBoardControls; // <<<<<
    // drift/idle timers for rewards
    private float _driftTimer = 0f;
    private float _nextDriftRewardAt = 1f; // reward each 1s of sustained drift
    private float _idleTimer = 0f; // time stationary counter
    private float _straightDriftTimer = 0f; // timer for drifting while going straight

    private void Update() {
        if (LongBoardControls == null) LongBoardControls = gameObject.GetComponent<LongBoardControls>();
        if (!LongBoardControls.grounded) { tiempoVida += Time.deltaTime; };
        if (LongBoardControls.grounded) { tiempoVida = 0; }
        if(tiempoVida > 2.5f) {
            SetReward(-5.0f);
            EndEpisode();
            tiempoVida = 0.0f;
        }

        // --- Sustained drift reward (Option A) ---
        // Only reward drift when not on a straight (dirDotABS low) and agent is steering
        bool onNotStraight = LongBoardControls != null && LongBoardControls.dirDotABS < 0.9f;
        bool isSteering = Mathf.Abs(giro) > 0.15f;
        if (LongBoardControls != null && LongBoardControls.drifting && LongBoardControls.speed0to1Probable > 0.2f && onNotStraight && isSteering) {
            _driftTimer += Time.deltaTime;
            if (_driftTimer >= _nextDriftRewardAt) {
                // reward for each full second of sustained, reasonably-fast drift
                AddReward(0.5f);
                _nextDriftRewardAt += 1f;
            }
        } else {
            _driftTimer = 0f;
            _nextDriftRewardAt = 1f;
        }

        // Penalize drifting on straightaways: if drifting but dirDotABS is very high (aligned), punish per second
        if (LongBoardControls != null && LongBoardControls.drifting && LongBoardControls.dirDotABS > 0.97f) {
            _straightDriftTimer += Time.deltaTime;
            if (_straightDriftTimer >= 1f) {
                AddReward(-0.5f);
                _straightDriftTimer = 0f;
            }
        } else {
            _straightDriftTimer = 0f;
        }

        // --- Speed reward: small continuous reward proportional to speed (encourages going fast)
        if (LongBoardControls != null) {
            // speed0to1Probable in [0,1]
            AddReward(LongBoardControls.speed0to1Probable * 0.08f * Time.deltaTime);
        }

        // --- Idle punishment: if nearly stopped on board, punish per second ---
        if (rb != null && LongBoardControls != null && LongBoardControls.grounded) {
            if (rb.linearVelocity.magnitude < 1f) {
                _idleTimer += Time.deltaTime;
                if (_idleTimer >= 1f) {
                    // punish for remaining idle 1s
                    AddReward(-0.2f);
                    _idleTimer = 0f;
                }
            } else {
                _idleTimer = 0f;
            }
        }
    }

    public override void Initialize() {
        initialPosition = transform.position;
        initialRotation = transform.rotation;
    }

    public override void OnEpisodeBegin() {
        LongBoardControls = gameObject.GetComponent<LongBoardControls>();
        transform.position = initialPosition;
        transform.rotation = initialRotation;

        rb = GetComponent<Rigidbody>();
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        Physics.SyncTransforms();
        LongBoardControls.EnableGameplay();
    }

    // ------ Metodos pal video ------ //
    public override void CollectObservations(VectorSensor sensor) {

        sensor.AddObservation(NormalizarDato(rb.linearVelocity.magnitude, 0.0f, 50.0f));
        sensor.AddObservation(rb.angularVelocity.y);
        sensor.AddObservation(transform.InverseTransformDirection(rb.linearVelocity));

    }

    public override void OnActionReceived(ActionBuffers actionBuffers) {
        
        
        // --- Acciones --- //
        giro = actionBuffers.ContinuousActions[0];
        speedUp = actionBuffers.ContinuousActions[1];

        int driftear = actionBuffers.DiscreteActions[0];

        drift = driftear == 1;

        // small per-step alive reward (already increased earlier)
        AddReward(0.03f);

        // reward for braking usage: if agent brakes while moving fast, small positive reward
        if (speedUp < -0.5f && rb != null && rb.linearVelocity.magnitude > 4f && LongBoardControls != null && LongBoardControls.grounded) {
            AddReward(0.05f);
        }

        LongBoardControls.SendActions(giro, drift, speedUp);

    }
    // ------ Metodos pal video ------ //
    public override void Heuristic(in ActionBuffers actionsOut) {
        // Esto es por is queremos que el humano controle al agente
    }
    private void OnCollisionEnter(Collision collision) {
        /*
            if (Academy.Instance.IsCommunicatorOn) {
            }
         
            if (gameObject.CompareTag("Obstacle")) {
                AddReward(-0.3f);
            }
            else {
                AddReward(-1.0f);
                EndEpisode();
            }
        */
    }

    private void OnTriggerEnter(Collider other) {
        /*
        if (other.gameObject.CompareTag("Checkpoint")) {
            AddReward(0.5f);
        }
        if (other.gameObject.CompareTag("FinishGoal")) {
            AddReward(5.0f);
        }
        if (other.gameObject.CompareTag("Bit")) {
            AddReward(0.3f);
        }
        */
    }

    private float NormalizarDato(float currentValue, float minValue, float maxValue) {
        return (currentValue - minValue) / (maxValue - minValue);
    }


}
