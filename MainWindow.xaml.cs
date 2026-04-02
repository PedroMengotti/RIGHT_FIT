//------------------------------------------------------------------------------
//
//      RIGHT_FIT
//      por Pedro Mengotti
//
//------------------------------------------------------------------------------

namespace Microsoft.Samples.Kinect.SpeechBasics
{
    using Microsoft.Kinect;
    using Microsoft.Speech.AudioFormat;
    using Microsoft.Speech.Recognition;
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.IO;
    using System.Text;
    using System.Threading.Tasks;
    using System.Windows;
    using System.Windows.Documents;
    using System.Windows.Media;

    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Design", "CA1001:TypesThatOwnDisposableFieldsShouldBeDisposable",
        Justification = "In a full-fledged application, the SpeechRecognitionEngine object should be properly disposed. For the sake of simplicity, we're omitting that code in this sample.")]
    public partial class MainWindow : Window
    {
        /// <summary>
        /// Resource key for medium-gray-colored brush.
        /// </summary>
        private const string MediumGreyBrushKey = "MediumGreyBrush";

        private int Peso_actual;

        /// <summary>
        /// Active Kinect sensor.
        /// </summary>
        private KinectSensor sensor;

        /// <summary>
        /// Speech recognition engine using audio data from Kinect.
        /// </summary>
        private SpeechRecognitionEngine speechEngine;

        /// <summary>
        /// List of all UI span elements used to select recognized text.
        /// </summary>
        private List<Span> recognitionSpans;


        /// <summary>
        /// Initializes a new instance of the MainWindow class.
        /// </summary>
        public MainWindow()
        {
            InitializeComponent();
        }

        private enum Estado
        {
            Inicio,
            Seleccion_Usuario,
            Confirm_Usuario,
            Menu,
            Sellect_Ej,
            Inicio_Biceps,
            Biceps_Pose_1,
            Biceps_Pose_2,
            Biceps_Fin,
            Fin_Entreno,
            None
        }

        /// <summary>
        /// Enumeration of directions in which turtle may be facing.
        /// </summary>
        private enum Ejercicio
        {
            biceps
        };

        private Estado estado = Estado.Inicio;



        

        /// <summary>
        /// Gets the metadata for the speech recognizer (acoustic model) most suitable to
        /// process audio from Kinect device.
        /// </summary>
        /// <returns>
        /// RecognizerInfo if found, <code>null</code> otherwise.
        /// </returns>
        private static RecognizerInfo GetKinectRecognizer()
        {
            foreach (RecognizerInfo recognizer in SpeechRecognitionEngine.InstalledRecognizers())
            {
                string value;
                recognizer.AdditionalInfo.TryGetValue("Kinect", out value);
                if ("True".Equals(value, StringComparison.OrdinalIgnoreCase) && "es-ES".Equals(recognizer.Culture.Name, StringComparison.OrdinalIgnoreCase))
                {
                    return recognizer;
                }
            }

            return null;
        }


        private Choices direccionNumeros()
        {
            var numeros = new Choices();
            numeros.Add("uno");
            numeros.Add("dos");
            numeros.Add("tres");
            numeros.Add("cuatro");
            numeros.Add("cinco");
            numeros.Add("seis");
            numeros.Add("siete");
            numeros.Add("ocho");
            numeros.Add("nueve");
            numeros.Add("diez");
            numeros.Add("once");
            numeros.Add("doce");
            numeros.Add("trece");
            numeros.Add("catorce");
            numeros.Add("quince");
            numeros.Add("dieciseis");
            numeros.Add("diecisiete");
            numeros.Add("dieciocho");
            numeros.Add("diecinueve");
            numeros.Add("veinte");
            numeros.Add("veintiuno");
            numeros.Add("veintidos");
            numeros.Add("veintitres");
            numeros.Add("veinticuatro");
            numeros.Add("veinticinco");
            numeros.Add("veintiseis");
            numeros.Add("veintisiete");
            numeros.Add("veintiocho");
            numeros.Add("veintinueve");
            numeros.Add("treinta");
            numeros.Add("treinta y uno");
            numeros.Add("treinta y dos");
            numeros.Add("treinta y tres");
            numeros.Add("treinta y cuatro");
            numeros.Add("treinta y cinco");
            numeros.Add("treinta y seis");
            numeros.Add("treinta y siete");
            numeros.Add("treinta y ocho");
            numeros.Add("treinta y nueve");
            numeros.Add("cuarenta");
            numeros.Add("cuarenta y uno");
            numeros.Add("cuarenta y dos");
            numeros.Add("cuarenta y tres");
            numeros.Add("cuarenta y cuatro");
            numeros.Add("cuarenta y cinco");
            numeros.Add("cuarenta y seis");
            numeros.Add("cuarenta y siete");
            numeros.Add("cuarenta y ocho");
            numeros.Add("cuarenta y nueve");
            numeros.Add("cincuenta");

            return numeros;
        }

        /// <summary>
        /// Execute initialization tasks.
        /// </summary>
        /// <param name="sender">object sending the event</param>
        /// <param name="e">event arguments</param>
        private async void WindowLoaded(object sender, RoutedEventArgs e)
        {
            Peso_actual = 0;
            // Look through all sensors and start the first connected one.
            // This requires that a Kinect is connected at the time of app startup.
            // To make your app robust against plug/unplug, 
            // it is recommended to use KinectSensorChooser provided in Microsoft.Kinect.Toolkit (See components in Toolkit Browser).
            foreach (var potentialSensor in KinectSensor.KinectSensors)
            {
                if (potentialSensor.Status == KinectStatus.Connected)
                {
                    this.sensor = potentialSensor;
                    break;
                }
            }

            if (null != this.sensor)
            {
                try
                {
                    // Start the sensor!
                    this.sensor.Start();
                }
                catch (IOException)
                {
                    // Some other application is streaming from the same Kinect sensor
                    this.sensor = null;
                }
            }

            if (null == this.sensor)
            {
                this.statusBarText.Text = Properties.Resources.NoKinectReady;
                return;
            }
            GridPrincipalApp.Visibility = Visibility.Collapsed;
            await Task.Delay(3500);
            GridInicioSplash.Visibility = Visibility.Collapsed;
            GridSeleccion_Usuario.Visibility = Visibility.Visible;

            RecognizerInfo ri = GetKinectRecognizer();

            if (null != ri)
            {
                //recognitionSpans = new List<Span> { forwardSpan, backSpan, rightSpan, leftSpan };

                this.speechEngine = new SpeechRecognitionEngine(ri.Id);

                /****************************************************************
                * 
                * Use this code to create grammar programmatically rather than from
                * a grammar file.
                */
                var ejercicios = new Choices();
                ejercicios.Add("biceps");
                ejercicios.Add("sentadilla");


                var numeros = direccionNumeros();

                

                var gb = new GrammarBuilder { Culture = ri.Culture };
                gb.Append(ejercicios);
                gb.Append(numeros);

                var g = new Grammar(gb);



                // Create a grammar from grammar definition XML file.
                //using (var memoryStream = new MemoryStream(Encoding.ASCII.GetBytes(Properties.Resources.SpeechGrammar)))
                //               {
                //                   var g = new Grammar(memoryStream);
                speechEngine.LoadGrammar(g);
                //               }

                speechEngine.SpeechRecognized += SpeechRecognized;
                speechEngine.SpeechRecognitionRejected += SpeechRejected;

                // For long recognition sessions (a few hours or more), it may be beneficial to turn off adaptation of the acoustic model. 
                // This will prevent recognition accuracy from degrading over time.
                ////speechEngine.UpdateRecognizerSetting("AdaptationOn", 0);

                speechEngine.SetInputToAudioStream(
                    sensor.AudioSource.Start(), new SpeechAudioFormatInfo(EncodingFormat.Pcm, 16000, 16, 1, 32000, 2, null));
                speechEngine.RecognizeAsync(RecognizeMode.Multiple);
            }
            else
            {
                this.statusBarText.Text = Properties.Resources.NoSpeechRecognizer;
            }
        }

        /// <summary>
        /// Execute uninitialization tasks.
        /// </summary>
        /// <param name="sender">object sending the event.</param>
        /// <param name="e">event arguments.</param>
        private void WindowClosing(object sender, CancelEventArgs e)
        {
            if (null != this.sensor)
            {
                this.sensor.AudioSource.Stop();

                this.sensor.Stop();
                this.sensor = null;
            }

            if (null != this.speechEngine)
            {
                this.speechEngine.SpeechRecognized -= SpeechRecognized;
                this.speechEngine.SpeechRecognitionRejected -= SpeechRejected;
                this.speechEngine.RecognizeAsyncStop();
            }
        }

        /// <summary>
        /// Remove any highlighting from recognition instructions.
        /// </summary>
        private void ClearRecognitionHighlights()
        {
//            foreach (Span span in recognitionSpans)
//            {
//                span.Foreground = (Brush)this.Resources[MediumGreyBrushKey];
//                span.FontWeight = FontWeights.Normal;
//            }
        }

        /// <summary>
        /// Handler for recognized speech events.
        /// </summary>
        /// <param name="sender">object sending the event.</param>
        /// <param name="e">event arguments.</param>
        private async void SpeechRecognized(object sender, SpeechRecognizedEventArgs e)
        {

            const double ConfidenceThreshold = 0.3;

            if (e.Result.Confidence >= ConfidenceThreshold)
            {
                string palabraDetectada = e.Result.Text.ToLower();      //Conversion a minusculas para Estado

                //MAQUINA ESTADOS PRINCIPAL:
                switch(estado) //Seleccion_Usuario
                {
                    case Estado.Inicio:

                        if (palabraDetectada.Equals("biceps"))
                        {
                            estado = Estado.Inicio_Biceps;
                            statusBarText.Text = "¿Cuántas repeticiones quieres hacer?";
                        }
                        break;
                }
            }
        
        }

        /// <summary>
        /// Handler for rejected speech events.
        /// </summary>
        /// <param name="sender">object sending the event.</param>
        /// <param name="e">event arguments.</param>
        private void SpeechRejected(object sender, SpeechRecognitionRejectedEventArgs e)
        {
            ClearRecognitionHighlights();
        }

    }
}