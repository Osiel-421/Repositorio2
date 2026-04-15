using UnityEngine;
using System.Collections.Generic;
using UnityEngine.InputSystem;
using System.Threading;
using System.IO;
using UnityEditor;


public class FlightThreadSin : MonoBehaviour
{
    public float speed = 50f;
    public float rotationSpeed = 100f;
    public Transform cameraTransform;
    public Vector2 movementInput;

    //Control de iteraciones
    public int turbulenceIterations = 1000000;

    //lista de vectores de posición calculados
    private List<Vector3> turbulenceForces = new List<Vector3>();


    //Variablñes para manipula el hilo decundario
    private Thread turbulenceThread; //La instancia del hilo secundario
    private bool isTurbulenceRunning = false; //Bandera para saber si sigue el calculo
    private bool stopTurbulenceThread = false; // Bandera para saber si el hilo terminó
    private float capturedTime; //Variable para almacenar el tiempo transcurrido

    //Bandera de control sobre lectura
    public bool read = false;
    public bool write = false;
    private object filelock = new object();


    // Ruta de almacenamiento de archivo
    string filepath;


    //Metodo para mover la nave
    public void OnMovement(InputValue value)
    {
        movementInput = value.Get<Vector2>();
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        filepath = Application.dataPath + "/TurbulenceData.txt";
        Debug.Log("Ruta al archivo:" + filepath);
    }

    // Update is called once per frame
    void Update()
    {

        if (cameraTransform == null)
        {
            Debug.LogError("No hay camara asignada");
            return;
        }

        //ACTIVIDAD 1:PROCESO EN HILO SECUNDARIO

        //TIEMPO TRANSCURRIDO
        capturedTime = Time.time;

        //PROCESO PESADO EN HILO SECUNDARIO
        if (!isTurbulenceRunning)
        {
            isTurbulenceRunning = true;
            stopTurbulenceThread = false;
            turbulenceThread = new Thread(() =>
            SimulateTurbulence(capturedTime));
            turbulenceThread.Start();
        }



        //Mover la nave de forma linealmente

        Vector3 moveDirection = cameraTransform.forward * movementInput.y * speed * Time.deltaTime;
        this.transform.position += moveDirection;

        //Mover de la nave en rotación 
        float yaw = movementInput.x * rotationSpeed * Time.deltaTime;
        this.transform.Rotate(0, yaw, 0);



        //ACTIVIDAD 3: Sincronizar hilos
        if (write && !read)
        {
            TryReadFile();
                read = true;
        }


    }

    public void SimulateTurbulence(float time)
    {
        turbulenceForces.Clear();
        //Repeticiones
        for (int i = 0; i < turbulenceIterations; i++)
        {

            //Verificar si se debe detener el hilo
            if (stopTurbulenceThread)
            {
                break;
            }

            Vector3 force = new Vector3(
                Mathf.PerlinNoise(i * 0.001f, time) * 2 - 1,
                Mathf.PerlinNoise(i * 0.002f, time) * 2 - 1,
                Mathf.PerlinNoise(i * 0.003f, time) * 2 - 1

                );
            turbulenceForces.Add(force);

        }

        //Señal en consola de inicio del hilo
        Debug.Log("Iniciando simulación de turbulencia");

        Debug.Log("Escribiendo archivo...");

        //ACTIVIDAD 3: METODO PARA ESCRITURA DEL ARCHIVO
        


        lock (filelock)
        {
            //Escritura del archivo
            using (StreamWriter writer = new StreamWriter(filepath, false))
            {
                foreach (var force in turbulenceForces)
                {
                    writer.Write(force.ToString());
                }
                writer.Flush();
            }

        }

        Debug.Log("Archivo escrito");

        //Simulacin completa
        isTurbulenceRunning = false;
        write = false;





    }


    private void OnDestroy()
    {
        //Indicar el cierre del hilo secundario
        stopTurbulenceThread = true;

        //Verificar si el hilo existe y si se esta ejecuando
        if (turbulenceThread != null && turbulenceThread.IsAlive)
        {
            //Lo unimos al hilo principal y cerramos ejecución
            turbulenceThread.Join();
        }
    }
    void TryReadFile()
    {
        try
        {
            lock (filelock)
            {
                if (File.Exists(filepath))
                {
                    string content = File.ReadAllText(filepath);
                    Debug.Log("Archivo leído " + content);
                }
                else
                {
                    Debug.LogError("Ocurrio un problema");
                }
            }
        }
        catch (IOException ex)
        {
            Debug.LogError("Error de acceso al archivo" + ex.Message);
        }
    }
}