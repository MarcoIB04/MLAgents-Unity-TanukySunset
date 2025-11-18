using Unity.MLAgents;
using Unity.MLAgents.Sensors;
using Unity.MLAgents.Actuators;
using UnityEngine;
//using KartGame.KartSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;

public class TanukiAgent : Agent
{
    //public Transform sensores;
    float giro = 0.0f;
    float drift = 0.0f;
    float velocidad_Mag = 0.0f;
    float velocidad_Ang = 0.0f;
    float inclinacion = 0.0f;
    Vector3 initialPosition;
    Quaternion initialRotation;
    public Image accelImage;
    LongBoardControls longBoardControls;
    float tiempo = 0.0f;

    private void Update()
    {
        if (!longBoardControls.grounded) tiempo += Time.deltaTime;
        if (longBoardControls.grounded) tiempo = 0.0f;
        if(tiempo > 2.0f)
        {
            SetReward(-1.0f);
            EndEpisode();
            tiempo = 0.0f;
        }
    }

    public override void Initialize()
    {  // Es como el m�todo Start del agente
        initialPosition = transform.position;
        initialRotation = transform.rotation;
        longBoardControls = GetComponent<LongBoardControls>();
    }
    public override void OnEpisodeBegin()
    {  // Acciones a realizar al inicio de un episodio de entrenamiento
        transform.position = initialPosition;
        transform.rotation = initialRotation;
        GetComponent<Rigidbody>().linearVelocity = Vector3.zero;
        GetComponent<Rigidbody>().angularVelocity = Vector3.zero;
        Physics.SyncTransforms();
        longBoardControls.EnableGameplay();
    }
    private float Normalize(float maxValue, float minValue, float currentValue)
    { // Normalizar datos de los raycast
        return(currentValue - minValue) / (maxValue - minValue);
    }

    public override void CollectObservations(VectorSensor sensor)
    {  // Recolecta observaciones y arma el vector
        velocidad_Mag = transform.GetComponent<Rigidbody>().linearVelocity.magnitude;
        inclinacion = transform.eulerAngles.x;
        velocidad_Ang = transform.GetComponent<Rigidbody>().angularVelocity.y;
        sensor.AddObservation(Normalize(40.0f, 0.0f, velocidad_Mag));
        sensor.AddObservation(Normalize(350.0f, 0.0f, inclinacion));
        sensor.AddObservation(Normalize(8.0f, 0.0f, velocidad_Ang));
    }
    public override void OnActionReceived(ActionBuffers actionBuffers)
    {
        giro = actionBuffers.ContinuousActions[0];
        drift = actionBuffers.DiscreteActions[0] > 0 ? 1.0f : 0.0f;
        SetReward(0.1f);
        if (accelImage != null)
        {
            accelImage.fillAmount = Normalize(giro, -1.0f, 1.0f);
        }
        longBoardControls.SendGiro(giro);
        longBoardControls.SendDrift(drift);
    }

    //Cuando detecta colision quitas recompensas
    private void OnCollisionEnter(Collision collision)
    {
            //SetReward(-1.0f);
            //EndEpisode();
    }

    //Se utiliza para el control humano 
    public override void Heuristic(in ActionBuffers actionsOut)
    { // Get references to continuous and discrete action buffers
        var continuousActionsOut = actionsOut.ContinuousActions;
        var discreteActionsOut = actionsOut.DiscreteActions;
        continuousActionsOut[0] = Input.GetAxis("Horizontal");
    }

    public void AddRewardExternal(float reward)
    {
        SetReward(reward);
    }

}