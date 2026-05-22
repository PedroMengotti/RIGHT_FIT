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
    using System.Windows.Media.Imaging;

    using LiveCharts;
    using LiveCharts.Wpf; //para graficas

    using System.Windows.Threading;
    using System.Diagnostics;

    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Design", "CA1001:TypesThatOwnDisposableFieldsShouldBeDisposable",
        Justification = "In a full-fledged application, the SpeechRecognitionEngine object should be properly disposed. For the sake of simplicity, we're omitting that code in this sample.")]
    public partial class MainWindow : Window
    {
        //Variables a toquetear perrsonalización:
        int t_pantalla_inicio = 1;   //tiempo que está la pantalla de inicio en segundos
        int size_cabeza = 105;       //Tamaño cabeza avatar 105
        int rise_cabeza = 60;       //Cuanto se levanta la cabeza 60
        int size_flecha = 70;
        int rise_flecha = 30;
        int desp_flecha = 50;



        int correctitud_der_x;  //determina correctitud en su ej. der        Biceps:  1-> correcto; 0-> junto ; 2-> separado ;
        int correctitud_izq_x;  //determina correctitud en su ej. izq 

        bool correct_balan_der;  //determinna correctitud de balanceo; tue=ok;
        bool correct_balan_izq;

        int correct_pies_sent;     //1-> correcto; 0-> pies juntos; 2-> pies separados
        int correct_profundidad_sent; // 1-> correcto; 2-> adelanta mucho rodillas

        private BitmapImage avatarCabeza;
        private BitmapImage avatarCorrectCodoDer;
        private BitmapImage avatarCorrectCodoIzq;



        //Variable para contar repeticiones:
        private int repeticiones;

        //Variables para el uso de cronómetro:
        private DispatcherTimer timerUI;      // El reloj que actualiza la pantalla
        private Stopwatch cronometroInterno;  // El motor matemático exacto que mide el tiempo
        private List<TimeSpan> tiemposGuardados; // Una lista para guardar tus récords

        /// <summary>
        /// Width of output drawing
        /// </summary>
        private const float RenderWidth = 640.0f;

        /// <summary>
        /// Height of our output drawing
        /// </summary>
        private const float RenderHeight = 480.0f;

        /// <summary>
        /// Thickness of drawn joint lines
        /// </summary>
        private const double JointThickness = 3;

        /// <summary>
        /// Thickness of body center ellipse
        /// </summary>
        private const double BodyCenterThickness = 10;

        /// <summary>
        /// Thickness of clip edge rectangles
        /// </summary>
        private const double ClipBoundsThickness = 10; 

        private const double JointThicknessMano = 15;
        
        private const double JointThicknessCodoMalo = 7;

        /// <summary>
        /// Brush used to draw skeleton center point
        /// </summary>
        private readonly Brush centerPointBrush = Brushes.Blue;

        /// <summary>
        /// Brush used for drawing joints that are currently tracked
        /// </summary>
        private readonly Brush trackedJointBrush = new SolidColorBrush(Color.FromArgb(255, 68, 192, 68));

        /// <summary>
        /// Brush used for drawing joints that are currently inferred
        /// </summary>        
        private readonly Brush inferredJointBrush = Brushes.Yellow;

        /// <summary>
        /// Pen used for drawing bones that are currently tracked
        /// </summary>
        private readonly Pen trackedBonePen = new Pen(Brushes.Black, 12);

        /// <summary>
        /// Pen used for drawing bones that are currently inferred
        /// </summary>        
        private readonly Pen inferredBonePen = new Pen(Brushes.Gray, 1);

        /// <summary>
        /// Resource key for medium-gray-colored brush.
        /// </summary>
        private const string MediumGreyBrushKey = "MediumGreyBrush";


        /// <summary>
        /// Drawing group for skeleton rendering output
        /// </summary>
        private DrawingGroup drawingGroup;

        /// <summary>
        /// Drawing image that we will display
        /// </summary>
        private DrawingImage imageSource;

        /// <summary>
        /// Initializes a new instance of the MainWindow class.
        /// </summary>


        private int Peso_actual;
        private Ejercicio ejercicio_actual;
        private int usuario;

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

        private enum Ejercicio {             
            biceps,
            sentadilla,
            none
        }
        private enum Estado
        {
            Inicio,
            Seleccion_Usuario,
            Confirm_Usuario,
            Menu,
            Select_Ej,
            Select_Peso,
            Ver_Progress,
            Inicio_Biceps,
            Biceps_Pose_1,
            Biceps_Pose_2,
            Biceps_Fin,
            Fin_Entreno,
            Inicio_Sentadilla,
            Sentadilla_Pose_1,
            Sentadilla_Pose_2,
            Fin_Sentadilla,
            Espera_preparado,
            None
        }

        /// <summary>
        /// Enumeration of directions in which turtle may be facing.
        /// </summary>


        private Estado estado = Estado.Seleccion_Usuario;


        /// <summary>
        /// Draws indicators to show which edges are clipping skeleton data
        /// </summary>
        /// <param name="skeleton">skeleton to draw clipping information for</param>
        /// <param name="drawingContext">drawing context to draw to</param>
        private static void RenderClippedEdges(Skeleton skeleton, DrawingContext drawingContext)
        {
            if (skeleton.ClippedEdges.HasFlag(FrameEdges.Bottom))
            {
                drawingContext.DrawRectangle(
                    Brushes.Red,
                    null,
                    new Rect(0, RenderHeight - ClipBoundsThickness, RenderWidth, ClipBoundsThickness));
            }

            if (skeleton.ClippedEdges.HasFlag(FrameEdges.Top))
            {
                drawingContext.DrawRectangle(
                    Brushes.Red,
                    null,
                    new Rect(0, 0, RenderWidth, ClipBoundsThickness));
            }

            if (skeleton.ClippedEdges.HasFlag(FrameEdges.Left))
            {
                drawingContext.DrawRectangle(
                    Brushes.Red,
                    null,
                    new Rect(0, 0, ClipBoundsThickness, RenderHeight));
            }

            if (skeleton.ClippedEdges.HasFlag(FrameEdges.Right))
            {
                drawingContext.DrawRectangle(
                    Brushes.Red,
                    null,
                    new Rect(RenderWidth - ClipBoundsThickness, 0, ClipBoundsThickness, RenderHeight));
            }
        }


        private void CargarGraficoProgreso()
        {
            string rutaArchivo = $"usuario{usuario}.txt";

            // Creamos dos listas separadas, una para cada ejercicio
            ChartValues<double> pesosBiceps = new ChartValues<double>();
            ChartValues<double> pesosSentadilla = new ChartValues<double>();
            List<string> fechas = new List<string>();

            if (File.Exists(rutaArchivo))
            {
                string[] lineasHistorial = File.ReadAllLines(rutaArchivo);

                foreach (string linea in lineasHistorial)
                {
                    string[] datos = linea.Split(';');

                    if (datos.Length >= 5)
                    {
                        string pesoString = datos[2].Replace("kg", "");

                        if (double.TryParse(pesoString, out double pesoLimpio))
                        {
                            // Guardamos la fecha
                            string fechaCorta = datos[0].Substring(0, 10);
                            if (!fechas.Contains(fechaCorta))
                            {
                                fechas.Add(fechaCorta); // Así evitamos que la misma fecha salga 20 veces abajo
                            }

                            // Separamos los datos según el ejercicio que ponga en el archivo
                            if (datos[1] == "biceps")
                            {
                                pesosBiceps.Add(pesoLimpio);
                            }
                            else if (datos[1] == "sentadilla")
                            {
                                pesosSentadilla.Add(pesoLimpio);
                            }
                        }
                    }
                }
            }

            // Dibujamos el gráfico
            Dispatcher.Invoke(() => {

                SeriesCollection misSeries = new SeriesCollection();

                // Solo añadimos la línea de Bíceps si hay datos
                if (pesosBiceps.Count > 0)
                {
                    misSeries.Add(new LineSeries
                    {
                        Title = "Bíceps (Kg)",
                        Values = pesosBiceps,
                        PointGeometrySize = 15,
                        Stroke = Brushes.LimeGreen,
                        Fill = new SolidColorBrush(Color.FromArgb(30, 50, 205, 50))
                    });
                }

                // Solo añadimos la línea de Sentadilla si hay datos
                if (pesosSentadilla.Count > 0)
                {
                    misSeries.Add(new LineSeries
                    {
                        Title = "Sentadilla (Kg)",
                        Values = pesosSentadilla,
                        PointGeometrySize = 15,
                        Stroke = Brushes.DeepSkyBlue, // Color azul para diferenciarlo
                        Fill = new SolidColorBrush(Color.FromArgb(30, 0, 191, 255))
                    });
                }

                GraficoProgreso.Series = misSeries;
                GraficoProgreso.AxisX[0].Labels = fechas.ToArray();
            });
        }

        //mostrar progreso para verProgreso
        private void VerProgresoHstorial(int user)
        {
            string rutaArchivo;
            if (user == 1) rutaArchivo = "usuario1.txt";
            else if (user == 2) rutaArchivo = "usuario2.txt";
            else rutaArchivo = "usuario3.txt";   


            //existe?
            if (File.Exists(rutaArchivo))
            {
                string[] lineasHistorial = File.ReadAllLines(rutaArchivo);

                for (int i = lineasHistorial.Length - 1; i >= 0; i--)
                {
                    string linea = lineasHistorial[i];
                    string[] datos = linea.Split(';');
                    // datos[0] = Fecha, datos[1] = Ejercicio, datos[2] = Peso, etc.

                    // txtHistorial.Text += $"• {datos[0]} - {datos[1]}: {datos[3]} con {datos[2]} en {datos[4]}\n";
                }
            }
            else
            {
                // txtHistorial.Text = "Aún no hay entrenamientos registrados.";
            }
        }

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

        void MyKinect_ColorFrameReady(object sender, ColorImageFrameReadyEventArgs e)
        {
            using (ColorImageFrame colorFrame = e.OpenColorImageFrame())
            {
                if (colorFrame == null) return;
                byte[] colorData = new byte[colorFrame.PixelDataLength];
                colorFrame.CopyPixelDataTo(colorData);
                /*               kinectVideo.Source = BitmapSource.Create(
                                   colorFrame.Width, colorFrame.Height,
                                   96, 96,
                                   PixelFormats.Bgr32,
                                   null,
                                   colorData,
                                   colorFrame.Width * colorFrame.BytesPerPixel);*/

               VideoRGB.Source = BitmapSource.Create(
               colorFrame.Width, colorFrame.Height,
               96, 96,
               PixelFormats.Bgr32,
               null,
               colorData,
               colorFrame.Width * colorFrame.BytesPerPixel);
            }


        }

        private int ConvertirPalabraAPeso(string palabra)
        {
            var mapaNumeros = new Dictionary<string, int>()
    {
        {"uno", 1}, {"dos", 2}, {"tres", 3}, {"cuatro", 4}, {"cinco", 5},
        {"seis", 6}, {"siete", 7}, {"ocho", 8}, {"nueve", 9}, {"diez", 10},
        {"once", 11}, {"doce", 12}, {"trece", 13}, {"catorce", 14}, {"quince", 15},
        {"dieciseis", 16}, {"diecisiete", 17}, {"dieciocho", 18}, {"diecinueve", 19}, {"veinte", 20},
        {"veintiuno", 21}, {"veintidos", 22}, {"veintitres", 23}, {"veinticuatro", 24}, {"veinticinco", 25},
        {"veintiseis", 26}, {"veintisiete", 27}, {"veintiocho", 28}, {"veintinueve", 29}, {"treinta", 30},
        {"treinta y uno", 31}, {"treinta y dos", 32}, {"treinta y tres", 33}, {"treinta y cuatro", 34}, {"treinta y cinco", 35},
        {"treinta y seis", 36}, {"treinta y siete", 37}, {"treinta y ocho", 38}, {"treinta y nueve", 39}, {"cuarenta", 40},
        {"cuarenta y uno", 41}, {"cuarenta y dos", 42}, {"cuarenta y tres", 43}, {"cuarenta y cuatro", 44}, {"cuarenta y cinco", 45},
        {"cuarenta y seis", 46}, {"cuarenta y siete", 47}, {"cuarenta y ocho", 48}, {"cuarenta y nueve", 49}, {"cincuenta", 50}
    };
            if (mapaNumeros.ContainsKey(palabra))
            {
                return mapaNumeros[palabra]; // Devuelve el número (ej: 10)
            }

            return -1; // Devuelve -1 si dijo algo raro que no está en la lista (control de errores)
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


        //Actualización de cronometro:
        private void TimerUI_Tick(object sender, EventArgs e)
        {
            // Obtenemos el tiempo exacto que ha pasado
            TimeSpan tiempoTranscurrido = cronometroInterno.Elapsed;

            // formato Minutos:Segundos.Centésimas (Ej: 01:25.43)
            txtTiempoCronometro.Text = tiempoTranscurrido.ToString(@"mm\:ss\.ff");
        }

        /// <summary>
        /// Execute initialization tasks.
        /// </summary>
        /// <param name="sender">object sending the event</param>
        /// <param name="e">event arguments</param>
        private async void WindowLoaded(object sender, RoutedEventArgs e)
        {
            Peso_actual = 0;
            ejercicio_actual = Ejercicio.none;
         
            
           

            //para cronómetro:
            tiemposGuardados = new List<TimeSpan>();
            cronometroInterno = new Stopwatch();

            // Configuramos el timer para que actualice la pantalla cada poco tiempo (ej: cada 50 milisegundos)
            timerUI = new DispatcherTimer();
            timerUI.Interval = TimeSpan.FromMilliseconds(50);
            timerUI.Tick += TimerUI_Tick;

            Usuario_confirm3.Visibility = Visibility.Collapsed;
            Usuario_confirm2.Visibility = Visibility.Collapsed;
            Usuario_confirm1.Visibility = Visibility.Collapsed;
            GridConfirmar_Usuario.Visibility = Visibility.Collapsed;
            GridSeleccion_Usuario.Visibility = Visibility.Collapsed;

            avatarCabeza = new BitmapImage(new Uri("Images/Eye-head.png", UriKind.Relative));
            avatarCorrectCodoDer = new BitmapImage(new Uri("Images/RedArrow.png", UriKind.Relative));
            avatarCorrectCodoIzq = new BitmapImage(new Uri("Images/RedArrowIzq.png", UriKind.Relative));

            // Create the drawing group we'll use for drawing
            this.drawingGroup = new DrawingGroup();

            // Create an image source that we can use in our image control
            this.imageSource = new DrawingImage(this.drawingGroup);

            // Display the drawing using our image control
           Image.Source = this.imageSource;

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
                this.sensor.SkeletonStream.Enable();
                sensor.ColorStream.Enable();
                sensor.ColorFrameReady += new EventHandler<ColorImageFrameReadyEventArgs>(MyKinect_ColorFrameReady);


                // Add an event handler to be called whenever there is new color frame data
                this.sensor.SkeletonFrameReady += this.SensorSkeletonFrameReady;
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
//                this.statusBarText.Text = Properties.Resources.NoKinectReady;
                return;
            }


//            GridPrincipalApp.Visibility = Visibility.Collapsed;
            await Task.Delay(t_pantalla_inicio*1000);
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
                var flujo = new Choices();
                flujo.Add("Si");
                flujo.Add("No");
                flujo.Add("Entrenar");
                flujo.Add("Ver Progreso");
                flujo.Add("Listo");
                flujo.Add("Fin");
                flujo.Add("Ejercicio");
                flujo.Add("Preparado");
                flujo.Add("Peso");

                var ejercicios = new Choices();
                ejercicios.Add("biceps");
                ejercicios.Add("sentadilla");


                var numeros = direccionNumeros();

                var agroupPalabras = new Choices();
                agroupPalabras.Add(flujo);
                agroupPalabras.Add(ejercicios);
                agroupPalabras.Add(numeros);

                var gb = new GrammarBuilder { Culture = ri.Culture };
                gb.Append(agroupPalabras);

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
                //this.statusBarText.Text = Properties.Resources.NoSpeechRecognizer;
            }
        }
        private int verificar_distPiesSentadilla(float distPieDer, float distPieIzq, float distHombroDer, float distHombroIzq)  //1-> correcto; 0-> pies juntos; 2-> pies separados
        {
            float margen = 0.06f;
            int resultado;
            float disthombros= Math.Abs(distHombroDer - distHombroIzq);
            float distpies = Math.Abs(distPieDer - distPieIzq);
            if(distpies < disthombros - margen) resultado = 0; // Pies demasiado juntos
            else if (distpies > disthombros + margen) resultado = 2; // Pies demasiado separados
            else resultado = 1; // Pies en posición correcta
            return resultado; // Devuelve true si la posición es correcta
        }

        private int verificar_profundidad_pie_sentadilla(float profTobilloDer, float profTobilloIzq, float profRodillaDer, float profRodillaIzq) // 1-> correcto; 0-> no baja suficiente; 2-> baja demasiado
        {
           
            int resultado;
            float profundidad = (profTobilloDer + profTobilloIzq) / 2 - (profRodillaDer + profRodillaIzq) / 2;
            if (profundidad < 0.15f) resultado = 1; // rodillas no superan tobillo
            else resultado = 2; // rodillas adelantan demasiado a pies
            return resultado;
        }

        private bool verificar_balanceo_biceps(float profCodo, float profHombro)
        {

            return Math.Abs(profCodo - profHombro) <= 0.15f;
        }

        private int verificar_correctitud_biceps(float distCodo, float distHombro, bool esDerecho)    // 1-> correcto; 0-> junto ; 2-> separado ; -1 -> balanceo
        {
            int correctitud = 1;

            float diferencia = distCodo - distHombro;

            if (esDerecho)
            {
                //der:
                if (diferencia > 0.15f) correctitud = 2; // Separado
                if (diferencia < -0.10f) correctitud = 0; // Junto (dejamos un poco de margen para rozar el cuerpo)
            }
            else
            {
                //izq
                if (diferencia < -0.15f) correctitud= 2; // Separado
                if (diferencia > 0.10f) correctitud = 0; // Junto
            }

            return correctitud; // Correcto
        }

        /// <summary>
        /// Event handler for Kinect sensor's SkeletonFrameReady event
        /// </summary>
        /// <param name="sender">object sending the event</param>
        /// <param name="e">event arguments</param>
        private void SensorSkeletonFrameReady(object sender, SkeletonFrameReadyEventArgs e)
        {
            Skeleton[] skeletons = new Skeleton[0];

            using (SkeletonFrame skeletonFrame = e.OpenSkeletonFrame())
            {
                if (skeletonFrame != null)
                {
                    skeletons = new Skeleton[skeletonFrame.SkeletonArrayLength];
                    skeletonFrame.CopySkeletonDataTo(skeletons);
                }
            }

            using (DrawingContext dc = this.drawingGroup.Open())
            {
                // Draw a transparent background to set the render size
                dc.DrawRectangle(Brushes.Transparent, null, new Rect(0.0, 0.0, RenderWidth, RenderHeight));

                if (skeletons.Length != 0)
                {
                    foreach (Skeleton skel in skeletons)
                    {
                        RenderClippedEdges(skel, dc);

                        if (skel.TrackingState == SkeletonTrackingState.Tracked)
                        {
                            this.DrawBonesAndJoints(skel, dc);
                            // extraemos las articulaciones para bíceps
                            Joint manoDer = skel.Joints[JointType.HandRight];
                            Joint hombroDer = skel.Joints[JointType.ShoulderRight];
                            Joint codoDer = skel.Joints[JointType.ElbowRight];
                            Joint caderaDer = skel.Joints[JointType.HipRight];
                            Joint caderaIzq = skel.Joints[JointType.HipLeft];
                            Joint manoIzq = skel.Joints[JointType.HandLeft];
                            Joint hombroIzq = skel.Joints[JointType.ShoulderLeft];
                            Joint codoIzq = skel.Joints[JointType.ElbowLeft];
                            Joint rodillaDer = skel.Joints[JointType.KneeRight];
                            Joint rodillaIzq = skel.Joints[JointType.KneeLeft];
                            Joint tobilloDer = skel.Joints[JointType.AnkleRight];
                            Joint tobilloIzq = skel.Joints[JointType.AnkleLeft];



                            // Solo calculamos si la cámara está viendo el brazo claramente
                            if (manoDer.TrackingState == JointTrackingState.Tracked &&
                                codoDer.TrackingState == JointTrackingState.Tracked)
                            {
                                // Posiciones en el eje Y (Altura en metros)
                                float alturaCaderaIzq = caderaIzq.Position.Y;
                                float alturaCaderaDer = caderaDer.Position.Y;

                                float alturaManoDer = manoDer.Position.Y;
                                float alturaCodoDer = codoDer.Position.Y;
                                float alturaHombroDer = hombroDer.Position.Y;
                                float alturaManoIzq = manoIzq.Position.Y;
                                float alturaCodoIzq = codoIzq.Position.Y;
                                float alturaHombroIzq = hombroIzq.Position.Y;

                                float distCodoDer = codoDer.Position.X;
                                float distCodoIzq = codoIzq.Position.X;
                                float distHombroDer = hombroDer.Position.X;
                                float distHombroIzq = hombroIzq.Position.X;

                                float profCodoDer = codoDer.Position.Z;
                                float profCodoIzq = codoIzq.Position.Z;
                                float profHombroDer = hombroDer.Position.Z;
                                float profHombroIzq = hombroIzq.Position.Z;

                                float distCaderaDer = caderaDer.Position.X;
                                float distCaderaIzq = caderaIzq.Position.X;
                                float distRodillaDer = rodillaDer.Position.X;
                                float distRodillaIzq = rodillaIzq.Position.X;
                                float distTobilloDer = tobilloDer.Position.X;
                                float distTobilloIzq = tobilloIzq.Position.X;

                                float profRodillaDer = rodillaDer.Position.Z;
                                float profRodillaIzq = rodillaIzq.Position.Z;
                                float profCaderaDer = caderaDer.Position.Z;
                                float profCaderaIzq = caderaIzq.Position.Z;
                                float profTobilloDer = tobilloDer.Position.Z;
                                float profTobilloIzq = tobilloIzq.Position.Z;

                                float alturaRodillaDer = rodillaDer.Position.Y;
                                float alturaRodillaIzq = rodillaIzq.Position.Y;
                                float alturaTobilloDer = tobilloDer.Position.Y;
                                float alturaTobilloIzq = tobilloIzq.Position.Y;





                                correctitud_der_x = 1;    // 1-> correcto; 0-> junto ; 2-> separado ; -1 -> balanceo
                                correctitud_izq_x = 1;
                                correct_balan_der = true;
                                correct_balan_izq = true;

                                correct_pies_sent = 1;
                                correct_profundidad_sent = 1;



                                switch (estado) ///////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////////
                                {
                                    case Estado.Inicio_Biceps:
                                        repeticiones = 0;
                                        correct_balan_der = verificar_balanceo_biceps(profCodoDer, profHombroDer);
                                        correct_balan_izq = verificar_balanceo_biceps(profCodoIzq, profHombroIzq);
                                        correctitud_der_x = verificar_correctitud_biceps(distCodoDer, distHombroDer, true);
                                        correctitud_izq_x = verificar_correctitud_biceps(distCodoIzq, distHombroIzq, false);
                                        if ((alturaManoDer < alturaCaderaDer - 0.15f) && (alturaManoIzq < alturaCaderaIzq - 0.15f) && (correctitud_der_x == 1) && (correctitud_izq_x == 1) && correct_balan_der && correct_balan_der)
                                        {
                                            estado = Estado.Biceps_Pose_1; // Brazo abajo, listo para subir
                                            Dispatcher.Invoke(() =>
                                            {
                                                // GridBicepsPose1.Visibility = Visibility.Collapsed;
                                                // GridBicepsPose2.Visibility = Visibility.Visible;
                                                Biceps_start_pose.Visibility = Visibility.Collapsed;
                                                Bicep_start_pose2.Visibility = Visibility.Collapsed;
                                                Biceps_final_pose.Visibility = Visibility.Visible;
                                                Biceps_final_pose2.Visibility = Visibility.Visible;

                                            });
                                        }
                                        break;

                                    case Estado.Biceps_Pose_1:
                                        correct_balan_der = verificar_balanceo_biceps(profCodoDer, profHombroDer);
                                        correct_balan_izq = verificar_balanceo_biceps(profCodoIzq, profHombroIzq);
                                        correctitud_der_x = verificar_correctitud_biceps(distCodoDer, distHombroDer, true);
                                        correctitud_izq_x = verificar_correctitud_biceps(distCodoIzq, distHombroIzq, false);
                                        // El usuario tiene el brazo abajo. Esperamos a que lo suba.
                                        if ((alturaManoDer > alturaHombroDer - 0.15f) && (alturaManoIzq > alturaHombroIzq - 0.15f) && (correctitud_der_x == 1) && (correctitud_izq_x == 1) && correct_balan_der && correct_balan_der)
                                        {
                                            estado = Estado.Biceps_Pose_2; // Brazo arriba

                                            Dispatcher.Invoke(() =>
                                            {
                                                // DENTRO DE DISPATCHER:
                                                txtPesoB.Text = Peso_actual.ToString();
                                                
                                                Biceps_start_pose.Visibility = Visibility.Visible;
                                                Bicep_start_pose2.Visibility = Visibility.Visible;
                                                Biceps_final_pose.Visibility = Visibility.Collapsed;
                                                Biceps_final_pose2.Visibility = Visibility.Collapsed;
                                            });
                                        }
                                        break;

                                    case Estado.Biceps_Pose_2:
                                        correct_balan_der = verificar_balanceo_biceps(profCodoDer, profHombroDer);
                                        correct_balan_izq = verificar_balanceo_biceps(profCodoIzq, profHombroIzq);
                                        correctitud_der_x = verificar_correctitud_biceps(distCodoDer, distHombroDer, true);
                                        correctitud_izq_x = verificar_correctitud_biceps(distCodoIzq, distHombroIzq, false);
                                        if ((alturaManoDer < alturaCaderaDer - 0.15f) && (alturaManoIzq < alturaCaderaIzq - 0.15f) && (correctitud_der_x == 1) && (correctitud_izq_x == 1) && correct_balan_der && correct_balan_der)
                                        {
                                            repeticiones++;
                                            estado = Estado.Biceps_Pose_1;

                                            Dispatcher.Invoke(() =>
                                            {
                                                // DENTRO DE DISPATCHER:
                                                txtRepeticionesB_Copiar.Text = repeticiones.ToString();

                                                Biceps_start_pose.Visibility = Visibility.Collapsed;
                                                Bicep_start_pose2.Visibility = Visibility.Collapsed;
                                                Biceps_final_pose.Visibility = Visibility.Visible;
                                                Biceps_final_pose2.Visibility = Visibility.Visible;
                                            });
                                        }
                                        break;

                                    case Estado.Inicio_Sentadilla:
                                        repeticiones = 0;
                                        correct_pies_sent=verificar_distPiesSentadilla(distTobilloDer, distTobilloIzq, distHombroDer, distHombroIzq);  //1-> correcto; 0-> pies juntos; 2-> pies separados
                                       

                                        if ((profCaderaDer <= profRodillaDer + 0.15f) && (profCaderaIzq <= profRodillaIzq + 0.15f) && //si piernas estiradas basicamente y bien separadas
                                            ((alturaCaderaDer - alturaRodillaDer) > (alturaRodillaDer - alturaTobilloDer)) && ((alturaCaderaIzq - alturaRodillaIzq) > (alturaRodillaIzq - alturaTobilloIzq))&&
                                            (correct_pies_sent == 1))
                                        {
                                            estado = Estado.Sentadilla_Pose_1;
                                            Dispatcher.Invoke(() =>
                                            {
                                                Sentadilla_start_pose.Visibility = Visibility.Collapsed;
                                                Sentadilla_final_pose.Visibility = Visibility.Visible;
                                                Sentadilla_final_pose2.Visibility = Visibility.Visible;
                                                Sentadilla_start_pose2.Visibility = Visibility.Collapsed; 
                                            });
                                        }
                                        break;
                                    case Estado.Sentadilla_Pose_1:
                                        correct_pies_sent = verificar_distPiesSentadilla(distTobilloDer, distTobilloIzq, distHombroDer, distHombroIzq);  //1-> correcto; 0-> pies juntos; 2-> pies separados
                                        correct_profundidad_sent = verificar_profundidad_pie_sentadilla(profTobilloDer, profTobilloIzq, profRodillaDer, profRodillaIzq); // 1-> correcto; 2-> se adelanta demasiado
                                       
                                        if(correct_profundidad_sent == 2)
                                        {
                                            Dispatcher.Invoke(() =>
                                            {
                                                txtCorrRod.Visibility = Visibility.Visible;
                                            });
                                        }
                                        else if ((profCaderaDer >= profRodillaDer - 0.15f) && (profCaderaIzq >= profRodillaIzq - 0.15f) && //si piernas flexionadas
                                            (alturaCaderaDer <= alturaRodillaDer + 0.35f) && (alturaCaderaIzq <= alturaRodillaIzq + 0.35f) && correct_pies_sent == 1)
                                        {
                                            txtCorrRod.Visibility = Visibility.Collapsed;
                                            estado = Estado.Sentadilla_Pose_2; // Posición baja de sentadilla
                                            Dispatcher.Invoke(() =>
                                            {
                                                Sentadilla_start_pose.Visibility = Visibility.Visible;
                                                Sentadilla_final_pose.Visibility = Visibility.Collapsed;
                                                Sentadilla_final_pose2.Visibility = Visibility.Collapsed;
                                                Sentadilla_start_pose2.Visibility = Visibility.Visible;
                                            });
                                        }
                                            break;
                                    case Estado.Sentadilla_Pose_2:
                                        correct_pies_sent = verificar_distPiesSentadilla(distTobilloDer, distTobilloIzq, distHombroDer, distHombroIzq);  //1-> correcto; 0-> pies juntos; 2-> pies separados
                                        correct_profundidad_sent = verificar_profundidad_pie_sentadilla(profTobilloDer, profTobilloIzq, profRodillaDer, profRodillaIzq); // 1-> correcto; 2-> se adelanta demasiado

                                        if(correct_profundidad_sent == 2)
                                        {
                                            Dispatcher.Invoke(() =>
                                            {
                                                txtCorrRod.Visibility = Visibility.Visible;
                                            });
                                        }
                                        else { 
                                            txtCorrRod.Visibility = Visibility.Collapsed;
                                            if ((profCaderaDer <= profRodillaDer + 0.15f) && (profCaderaIzq <= profRodillaIzq + 0.15f) && //si piernas estiradas basicamente
                                                ((alturaCaderaDer - alturaRodillaDer) > (alturaRodillaDer - alturaTobilloDer)) && ((alturaCaderaIzq - alturaRodillaIzq) > (alturaRodillaIzq - alturaTobilloIzq)) && (correct_pies_sent == 1))
                                            {
                                                repeticiones++;
                                                estado = Estado.Sentadilla_Pose_1; // Posición inicial de sentadilla, listo para bajar
                                                Dispatcher.Invoke(() =>
                                                {
                                                    txtRepeticionesB_Copiar1.Text = repeticiones.ToString();
                                                    Sentadilla_start_pose.Visibility = Visibility.Collapsed;
                                                    Sentadilla_final_pose.Visibility = Visibility.Visible;
                                                    Sentadilla_final_pose2.Visibility = Visibility.Visible;
                                                    Sentadilla_start_pose2.Visibility = Visibility.Collapsed;
                                                });
                                            }
                                        }
                                        break;

                                }
                            }
                    }
                        else if (skel.TrackingState == SkeletonTrackingState.PositionOnly)
                        {
                            dc.DrawEllipse(
                            this.centerPointBrush,
                            null,
                            this.SkeletonPointToScreen(skel.Position),
                            BodyCenterThickness,
                            BodyCenterThickness);
                        }
                    }
                }

                // prevent drawing outside of our render area
                this.drawingGroup.ClipGeometry = new RectangleGeometry(new Rect(0.0, 0.0, RenderWidth, RenderHeight));
            }
        }


        private void DrawBonesAndJoints(Skeleton skeleton, DrawingContext drawingContext)
        {
            // Render Torso
            //this.DrawBone(skeleton, drawingContext, JointType.Head, JointType.ShoulderCenter);

            Joint cabeza = skeleton.Joints[JointType.Head];
            Joint mano_der = skeleton.Joints[JointType.HandRight];
            Joint mano_izq = skeleton.Joints[JointType.HandLeft];

            Joint codo_der = skeleton.Joints[JointType.ElbowRight];
            Joint codo_izq = skeleton.Joints[JointType.ElbowLeft];

            Joint tobillo_der = skeleton.Joints[JointType.AnkleRight];
            Joint tobillo_izq = skeleton.Joints[JointType.AnkleLeft];

            //Correctitud: 1-> correcto; 0-> junto ; 2-> separado ; -1 -> balanceo

            // flechas braz der
            if (ejercicio_actual == Ejercicio.biceps)
            {
                // flechas brazo der
                if (codo_der.TrackingState == JointTrackingState.Tracked)
                {
                    Point pCodoDer = this.SkeletonPointToScreen(codo_der.Position);
                    if (correctitud_der_x == 2) // separado
                    {
                        Rect rectCodoDer = new Rect(pCodoDer.X - desp_flecha +20, pCodoDer.Y - rise_flecha, size_flecha, size_flecha);
                        drawingContext.DrawImage(this.avatarCorrectCodoIzq, rectCodoDer); // Apunta adentro
                    }
                    else if (correctitud_der_x == 0) // junto
                    {
                        Rect rectCodoDer = new Rect(pCodoDer.X + desp_flecha + 40, pCodoDer.Y - rise_flecha, size_flecha, size_flecha);
                        drawingContext.DrawImage(this.avatarCorrectCodoDer, rectCodoDer); // Apunta afuera
                    }
                }

                // flechas brazo izq
                if (codo_izq.TrackingState == JointTrackingState.Tracked)
                {
                    Point pCodoIzq = this.SkeletonPointToScreen(codo_izq.Position);
                    if (correctitud_izq_x == 2) // separado
                    {
                        Rect rectCodoIzq = new Rect(pCodoIzq.X + desp_flecha + 40, pCodoIzq.Y - rise_flecha, size_flecha, size_flecha);
                        drawingContext.DrawImage(this.avatarCorrectCodoDer, rectCodoIzq); // Apunta adentro
                    }
                    else if (correctitud_izq_x == 0) // junto
                    {
                        Rect rectCodoIzq = new Rect(pCodoIzq.X - desp_flecha + 20, pCodoIzq.Y - rise_flecha, size_flecha, size_flecha);
                        drawingContext.DrawImage(this.avatarCorrectCodoIzq, rectCodoIzq); // Apunta afuera
                    }
                }
            }

            // flechas sentadilla
            else if (ejercicio_actual == Ejercicio.sentadilla)
            {
                if (correct_pies_sent == 0) //pies juntos -> Flechas hacia fuer
                {
                    if (tobillo_der.TrackingState == JointTrackingState.Tracked)
                    {
                        Point pTobilloDer = this.SkeletonPointToScreen(tobillo_der.Position);
                        Rect rectTobilloDer = new Rect(pTobilloDer.X , pTobilloDer.Y - rise_flecha, size_flecha, size_flecha);
                        drawingContext.DrawImage(this.avatarCorrectCodoDer, rectTobilloDer);
                    }
                    if (tobillo_izq.TrackingState == JointTrackingState.Tracked)
                    {
                        Point pTobilloIzq = this.SkeletonPointToScreen(tobillo_izq.Position);
                        Rect rectTobilloIzq = new Rect(pTobilloIzq.X - desp_flecha, pTobilloIzq.Y - rise_flecha, size_flecha, size_flecha);
                        drawingContext.DrawImage(this.avatarCorrectCodoIzq, rectTobilloIzq);
                    }
                }
                else if (correct_pies_sent == 2) //pies sep -> flechas hacia dent
                {
                    if (tobillo_der.TrackingState == JointTrackingState.Tracked)
                    {
                        Point pTobilloDer = this.SkeletonPointToScreen(tobillo_der.Position);
                        Rect rectTobilloDer = new Rect(pTobilloDer.X - desp_flecha - 20, pTobilloDer.Y - rise_flecha, size_flecha, size_flecha);
                        drawingContext.DrawImage(this.avatarCorrectCodoIzq, rectTobilloDer);
                    }
                    if (tobillo_izq.TrackingState == JointTrackingState.Tracked)
                    {
                        Point pTobilloIzq = this.SkeletonPointToScreen(tobillo_izq.Position);
                        Rect rectTobilloIzq = new Rect(pTobilloIzq.X + desp_flecha - 20, pTobilloIzq.Y - rise_flecha, size_flecha, size_flecha);
                        drawingContext.DrawImage(this.avatarCorrectCodoDer, rectTobilloIzq);
                    }
                }
            }

            if (cabeza.TrackingState == JointTrackingState.Tracked)
            {
                Point pCabeza = this.SkeletonPointToScreen(cabeza.Position);

                // Rect(X, Y, Ancho, Alto), desplazamiento imagen
                Rect rectCabeza = new Rect(pCabeza.X - rise_cabeza, pCabeza.Y - rise_cabeza, size_cabeza, size_cabeza);
                drawingContext.DrawImage(this.avatarCabeza, rectCabeza);
            }
            this.DrawBone(skeleton, drawingContext, JointType.ShoulderCenter, JointType.ShoulderLeft);
            this.DrawBone(skeleton, drawingContext, JointType.ShoulderCenter, JointType.ShoulderRight);
            this.DrawBone(skeleton, drawingContext, JointType.ShoulderCenter, JointType.Spine);
            this.DrawBone(skeleton, drawingContext, JointType.Spine, JointType.HipCenter);
            this.DrawBone(skeleton, drawingContext, JointType.HipCenter, JointType.HipLeft);
            this.DrawBone(skeleton, drawingContext, JointType.HipCenter, JointType.HipRight);

            // Left Arm
            this.DrawBone(skeleton, drawingContext, JointType.ShoulderLeft, JointType.ElbowLeft);
            this.DrawBone(skeleton, drawingContext, JointType.ElbowLeft, JointType.WristLeft);
            this.DrawBone(skeleton, drawingContext, JointType.WristLeft, JointType.HandLeft);

            // Right Arm
            this.DrawBone(skeleton, drawingContext, JointType.ShoulderRight, JointType.ElbowRight);
            this.DrawBone(skeleton, drawingContext, JointType.ElbowRight, JointType.WristRight);
            this.DrawBone(skeleton, drawingContext, JointType.WristRight, JointType.HandRight);

            // Left Leg
            this.DrawBone(skeleton, drawingContext, JointType.HipLeft, JointType.KneeLeft);
            this.DrawBone(skeleton, drawingContext, JointType.KneeLeft, JointType.AnkleLeft);
            this.DrawBone(skeleton, drawingContext, JointType.AnkleLeft, JointType.FootLeft);

            // Right Leg
            this.DrawBone(skeleton, drawingContext, JointType.HipRight, JointType.KneeRight);
            this.DrawBone(skeleton, drawingContext, JointType.KneeRight, JointType.AnkleRight);
            this.DrawBone(skeleton, drawingContext, JointType.AnkleRight, JointType.FootRight);

            // Render Joints
            foreach (Joint joint in skeleton.Joints)
            {
                Brush drawBrush = null;
                double grosorActual = JointThickness;

                if (joint.TrackingState == JointTrackingState.Tracked)
                {
                    drawBrush = this.trackedJointBrush;
                    if (joint.JointType == JointType.HandLeft || joint.JointType == JointType.HandRight)
                    {
                        grosorActual = JointThicknessMano;
                        drawBrush = Brushes.Black;
                    }
                    // si error
                    else if (((joint.JointType == JointType.ElbowRight) && ((!correct_balan_der) || (correctitud_der_x != 1))) || ((joint.JointType == JointType.ElbowLeft) && ((!correct_balan_izq) || (correctitud_izq_x != 1))))
                    {
                        drawBrush = Brushes.Red;

                        if ((joint.JointType == JointType.ElbowRight) && (!correct_balan_der) || ((joint.JointType == JointType.ElbowLeft) && (!correct_balan_izq)))
                        {
                            grosorActual = JointThicknessCodoMalo;
                        }

                    }
                    else if ((joint.JointType == JointType.KneeRight || joint.JointType == JointType.KneeLeft) && correct_profundidad_sent == 2)
                    {
                        // Si rodilla adelantada en sentadilla
                        drawBrush = Brushes.Red;
                        grosorActual = JointThicknessCodoMalo; // Aprovechamos el grosor que creaste para los codos
                    }
                }

                else if (joint.TrackingState == JointTrackingState.Inferred)
                {
                    drawBrush = this.inferredJointBrush;
                }

                if (drawBrush != null)
                {
                    drawingContext.DrawEllipse(drawBrush, null, this.SkeletonPointToScreen(joint.Position), grosorActual, grosorActual);
                }
            }
             
        }

        private Point SkeletonPointToScreen(SkeletonPoint skelpoint)
        {
            if (this.sensor == null)
            {
                return new Point(0, 0);
            }

            // Convert point to depth space.  
            DepthImagePoint depthPoint = this.sensor.CoordinateMapper.MapSkeletonPointToDepthPoint(skelpoint, DepthImageFormat.Resolution640x480Fps30);
            return new Point(depthPoint.X, depthPoint.Y);
        }

        /// <summary>
        /// Draws a bone line between two joints
        /// </summary>
        /// <param name="skeleton">skeleton to draw bones from</param>
        /// <param name="drawingContext">drawing context to draw to</param>
        /// <param name="jointType0">joint to start drawing from</param>
        /// <param name="jointType1">joint to end drawing at</param>
        private void DrawBone(Skeleton skeleton, DrawingContext drawingContext, JointType jointType0, JointType jointType1)
        {
            Joint joint0 = skeleton.Joints[jointType0];
            Joint joint1 = skeleton.Joints[jointType1];

            // If we can't find either of these joints, exit
            if (joint0.TrackingState == JointTrackingState.NotTracked ||
                joint1.TrackingState == JointTrackingState.NotTracked)
            {
                return;
            }

            // Don't draw if both points are inferred
            if (joint0.TrackingState == JointTrackingState.Inferred &&
                joint1.TrackingState == JointTrackingState.Inferred)
            {
                return;
            }

            // We assume all drawn bones are inferred unless BOTH joints are tracked
            Pen drawPen = this.inferredBonePen;
            if (joint0.TrackingState == JointTrackingState.Tracked && joint1.TrackingState == JointTrackingState.Tracked)
            {
                drawPen = this.trackedBonePen;
            }

            drawingContext.DrawLine(drawPen, this.SkeletonPointToScreen(joint0.Position), this.SkeletonPointToScreen(joint1.Position));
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
                this.sensor.SkeletonFrameReady -= this.SensorSkeletonFrameReady;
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
                switch (estado) //Seleccion_Usuario
                {
                    case Estado.Seleccion_Usuario:      //Seleccion de Usuario (falta files)
                        GridSeleccion_Usuario.Visibility = Visibility.Visible;
                        switch (palabraDetectada)
                        {
                            case "uno":
                                usuario = 1;
                                estado = Estado.Confirm_Usuario;


                                Dispatcher.Invoke(() => {
                                    GridConfirmar_Usuario.Visibility = Visibility.Visible;
                                    Usuario_confirm1.Visibility = Visibility.Visible;

                                    //                                    GridSeleccion_Usuario.Visibility = Visibility.Collapsed;
                                });
                                break;

                            case "dos":
                                usuario = 2;
                                estado = Estado.Confirm_Usuario;
                                Dispatcher.Invoke(() => {
                                    GridConfirmar_Usuario.Visibility = Visibility.Visible;
                                    Usuario_confirm2.Visibility = Visibility.Visible;
                                    //                                    GridSeleccion_Usuario.Visibility = Visibility.Collapsed;
                                });
                                break;

                            case "tres":
                                usuario = 3;
                                estado = Estado.Confirm_Usuario;
                                Dispatcher.Invoke(() => {
                                    GridConfirmar_Usuario.Visibility = Visibility.Visible;
                                    Usuario_confirm3.Visibility = Visibility.Visible;
                                    //                                    GridSeleccion_Usuario.Visibility = Visibility.Collapsed;
                                });
                                break;
                        }
                        break;

                    case Estado.Confirm_Usuario:        //Confirmacion de Usuario
                        switch (palabraDetectada)
                        {
                            case "si":
                                estado = Estado.Menu;
                                Dispatcher.Invoke(() => {
                                    // Limpiamos la confirmación
                                    Usuario_confirm3.Visibility = Visibility.Collapsed;
                                    Usuario_confirm2.Visibility = Visibility.Collapsed;
                                    Usuario_confirm1.Visibility = Visibility.Collapsed;
                                    GridSeleccion_Usuario.Visibility = Visibility.Collapsed;
                                    GridConfirmar_Usuario.Visibility = Visibility.Collapsed;

                                    //Visibilidad
                                    GridMenuAccion.Visibility = Visibility.Visible;
                                });
                                break;

                            case "no":
                                estado = Estado.Seleccion_Usuario; // Volvemos al estado anterior
                                Dispatcher.Invoke(() => {
                                    // Limpiamos la confirmación
                                    Usuario_confirm3.Visibility = Visibility.Collapsed;
                                    Usuario_confirm2.Visibility = Visibility.Collapsed;
                                    Usuario_confirm1.Visibility = Visibility.Collapsed;
                                    GridConfirmar_Usuario.Visibility = Visibility.Collapsed;

                                    // ¡IMPORTANTE! Volvemos a mostrar la pantalla principal
                                    GridSeleccion_Usuario.Visibility = Visibility.Visible;
                                });
                                break;
                        }
                        break;
                    case Estado.Menu:                   //Menu
                        switch (palabraDetectada)
                        {
                            // falta control Grid
                            case "entrenar":
                                estado = Estado.Select_Ej;
                                GridMenuAccion.Visibility = Visibility.Collapsed;
                                GridVerProgreso.Visibility = Visibility.Collapsed;

                                GridSeleccionEj.Visibility = Visibility.Visible;
                                Dispatcher.Invoke(() => {
                                    GridCronometro.Visibility = Visibility.Visible; // Mostramos el reloj
                                });

                                // ¡Arrancamos el reloj!
                                cronometroInterno.Restart();
                                timerUI.Start();

                                break;
                            case "ver progreso":                        
                                estado = Estado.Ver_Progress;
                                GridVerProgreso.Visibility = Visibility.Visible;
                                GridMenuAccion.Visibility = Visibility.Collapsed;
                                CargarGraficoProgreso();
                                break;
                            default:
                                break;
                        }
                        break;


                    case Estado.Select_Ej:              //Seleccion de Ejercicio
                        switch (palabraDetectada)
                        {
                            case "biceps":
                                GridSeleccionEj.Visibility = Visibility.Collapsed;
                                ejercicio_actual = Ejercicio.biceps;
                                estado = Estado.Select_Peso;
                                GridSeleccionPeso.Visibility = Visibility.Visible;
                                break;
                            case "sentadilla":
                                GridSeleccionEj.Visibility = Visibility.Collapsed;
                                ejercicio_actual = Ejercicio.sentadilla;
                                estado = Estado.Select_Peso;
                                GridSeleccionPeso.Visibility = Visibility.Visible;  
                                break;
                            default:
                                break;
                        }
                        break;

                    case Estado.Select_Peso:             // 1. Guardamos el peso
                        int pesoDetectado = ConvertirPalabraAPeso(palabraDetectada);
                        if (pesoDetectado != -1) // Si ha entendido el número correctamente
                        {
                            Peso_actual = pesoDetectado;
                            estado = Estado.Espera_preparado; // Pasamos a esperar la palabra mágica

                            
                            Dispatcher.Invoke(() => { GridSeleccionPeso.Visibility = Visibility.Collapsed; 
                            GridPreparado.Visibility = Visibility.Visible;
                            });
                        }
                        break;

                    case Estado.Espera_preparado:        // 2. Esperamos a que diga "Preparado"
                        if (palabraDetectada == "preparado")
                        {
                            GridPreparado.Visibility = Visibility.Collapsed;
                            repeticiones = 0; // Empezamos a contar desde cero

                            if (ejercicio_actual == Ejercicio.biceps)
                            {
                                estado = Estado.Inicio_Biceps; // Le damos el control a la cámara
                                Dispatcher.Invoke(() => {
                                    GridCronometro.Visibility = Visibility.Visible;
                                    GridBicepsPose1.Visibility = Visibility.Visible;
                                    txtPesoB.Text = Peso_actual.ToString() + " kg"; // Escribimos el peso
                                    txtRepeticionesB_Copiar.Text = "0";
                                });
                            }
                            else if (ejercicio_actual == Ejercicio.sentadilla)
                            {
                                estado = Estado.Inicio_Sentadilla; // Le damos el control a la cámara
                                Dispatcher.Invoke(() => {
                                    GridCronometro.Visibility = Visibility.Visible;
                                    GridSentadillaPose1.Visibility = Visibility.Visible;
                                    txtPesoB2.Text = Peso_actual.ToString() + " kg"; // Escribimos el peso
                                    txtRepeticionesB_Copiar1.Text = "0";
                                });
                            }

                            cronometroInterno.Restart();
                            timerUI.Start();
                        }
                        break;
                    /* case Estado.Inicio_Sentadilla:     //Inicio sentadilla
                         if(palabraDetectada == "preparado")
                         {
                             estado = Estado.Sentadilla_Pose_1;
                             repeticiones = 0;
                             Dispatcher.Invoke(() => {
                                 GridCronometro.Visibility = Visibility.Visible;
                                 GridSentadillaPose1.Visibility = Visibility.Visible;
                                 Sentadilla_start_pose.Visibility = Visibility.Visible;
                                 Sentadilla_start_pose2.Visibility = Visibility.Visible;
                                 Sentadilla_final_pose.Visibility = Visibility.Collapsed;
                                 Sentadilla_final_pose2.Visibility = Visibility.Collapsed;
                                 //txtRepeticionesA.Text = "0";
                             });
                             cronometroInterno.Restart();
                             timerUI.Start();
                         }
                         break;*/
                    /*case Estado.Sentadilla_Pose_1:
                    case Estado.Sentadilla_Pose_2:
                        if (palabraDetectada == "listo" || palabraDetectada == "fin")
                        {
                            estado = Estado.Fin_Sentadilla;
                            cronometroInterno.Stop();
                            timerUI.Stop();
                            //Fichero
                            TimeSpan tiempoFinalSentadilla = cronometroInterno.Elapsed;
                            tiemposGuardados.Add(tiempoFinalSentadilla);
                            string fecha = DateTime.Now.ToString("dd/MM/yyyy HH:mm");
                            string tiempoFormateado = tiempoFinalSentadilla.ToString(@"mm\:ss\.ff");
                            string lineaGuardar = $"{fecha};{ejercicio_actual};{Peso_actual}kg;{repeticiones} reps;{tiempoFormateado}\n";
                            if (usuario == 1) File.AppendAllText("usuario1.txt", lineaGuardar);
                            else if (usuario == 2) File.AppendAllText("usuario2.txt", lineaGuardar);
                            else if (usuario == 3) File.AppendAllText("usuario3.txt", lineaGuardar);
                            //interfaz
                            Dispatcher.Invoke(() => {
                                Sentadilla_final_pose.Visibility = Visibility.Collapsed;
                                Sentadilla_start_pose.Visibility = Visibility.Collapsed;
                                GridSentadillaPose1.Visibility = Visibility.Collapsed;
                                //GridSentadillaPose2.Visibility = Visibility.Collapsed;
                                GridCronometro.Visibility = Visibility.Collapsed;
                                GridFinSerie.Visibility = Visibility.Visible;
                                if (ejercicio_actual == Ejercicio.sentadilla)
                                {
                                    txt_ej_actual.Text = "Sentadillas";
                                }
                                txtPesoB1.Text = Peso_actual.ToString() + " kg";
                            });
                        }

                        break;*/

                    /* case Estado.Inicio_Biceps:          //inicio biceps
                         if (palabraDetectada == "preparado")
                         {
                             estado = Estado.Biceps_Pose_1;
                             repeticiones = 0;

                             Dispatcher.Invoke(() => {
                                 GridCronometro.Visibility = Visibility.Visible;
                                 GridBicepsPose1.Visibility = Visibility.Visible;

                                 Biceps_start_pose.Visibility = Visibility.Visible;
                                 Bicep_start_pose2.Visibility = Visibility.Visible;
                                 Biceps_final_pose.Visibility = Visibility.Collapsed;
                                 Biceps_final_pose2.Visibility = Visibility.Collapsed;

                                 //txtRepeticionesA.Text = "0";
                             });

                             cronometroInterno.Restart();
                             timerUI.Start();
                         }
                         break;*/

                    /*case Estado.Biceps_Pose_1:

                    case Estado.Biceps_Pose_2:
                        if (palabraDetectada == "listo" || palabraDetectada == "fin")
                        {

                            estado = Estado.Biceps_Fin;
                            cronometroInterno.Stop();
                            timerUI.Stop();

                            //Fichero
                            TimeSpan tiempoFinalBiceps = cronometroInterno.Elapsed;
                            tiemposGuardados.Add(tiempoFinalBiceps);

                            string fecha = DateTime.Now.ToString("dd/MM/yyyy HH:mm");
                            string tiempoFormateado = tiempoFinalBiceps.ToString(@"mm\:ss\.ff");
                            string lineaGuardar = $"{fecha};{ejercicio_actual};{Peso_actual}kg;{repeticiones} reps;{tiempoFormateado}\n";

                            if (usuario == 1) File.AppendAllText("usuario1.txt", lineaGuardar);
                            else if (usuario == 2) File.AppendAllText("usuario2.txt", lineaGuardar);
                            else if (usuario == 3) File.AppendAllText("usuario3.txt", lineaGuardar);

                            //interfaz
                            Dispatcher.Invoke(() => {
                                Biceps_final_pose.Visibility = Visibility.Collapsed;
                                Biceps_start_pose.Visibility = Visibility.Collapsed;
                                GridBicepsPose1.Visibility = Visibility.Collapsed;
                                //GridBicepsPose2.Visibility = Visibility.Collapsed;
                                GridCronometro.Visibility = Visibility.Collapsed;

                                GridFinSerie.Visibility = Visibility.Visible;

                                
                                if (ejercicio_actual == Ejercicio.biceps)
                                {
                                    txt_ej_actual.Text = "Bíceps";
                                }
                                txtPesoB1.Text = Peso_actual.ToString() + " kg";
                            });
                        }
                        break;*/


                    case Estado.Biceps_Pose_1:
                    case Estado.Biceps_Pose_2:
                    case Estado.Sentadilla_Pose_1:
                    case Estado.Sentadilla_Pose_2:

                        if (palabraDetectada == "listo" || palabraDetectada == "fin")
                        {
                            cronometroInterno.Stop();
                            timerUI.Stop();

                            if (ejercicio_actual == Ejercicio.biceps) estado = Estado.Biceps_Fin;
                            else if(ejercicio_actual==Ejercicio.sentadilla) estado = Estado.Fin_Sentadilla;

                            TimeSpan tiempoFinal = cronometroInterno.Elapsed;
                            tiemposGuardados.Add(tiempoFinal);

                            string fecha = DateTime.Now.ToString("dd/MM/yyyy HH:mm");
                            string tiempoFormateado = tiempoFinal.ToString(@"mm\:ss\.ff");
                            string lineaGuardar = $"{fecha};{ejercicio_actual};{Peso_actual}kg;{repeticiones} reps;{tiempoFormateado}\n";

                            if (usuario == 1) File.AppendAllText("usuario1.txt", lineaGuardar);
                            else if (usuario == 2) File.AppendAllText("usuario2.txt", lineaGuardar);
                            else if (usuario == 3) File.AppendAllText("usuario3.txt", lineaGuardar);

                            Dispatcher.Invoke(() => {

                                GridBicepsPose1.Visibility = Visibility.Collapsed;
                                GridSentadillaPose1.Visibility = Visibility.Collapsed;
                                Biceps_final_pose.Visibility = Visibility.Collapsed;
                                Biceps_start_pose.Visibility = Visibility.Collapsed;
                                Sentadilla_final_pose.Visibility = Visibility.Collapsed;
                                Sentadilla_start_pose.Visibility = Visibility.Collapsed;
                                GridCronometro.Visibility = Visibility.Collapsed;

                                GridFinSerie.Visibility = Visibility.Visible;

                                if (ejercicio_actual == Ejercicio.biceps) txt_ej_actual.Text = "Bíceps";
                                else if (ejercicio_actual == Ejercicio.sentadilla) txt_ej_actual.Text = "Sentadillas";

                                txtPesoB1.Text = Peso_actual.ToString() + " kg";
                            });
                        }
                        break;

                    case Estado.Fin_Sentadilla:
                    case Estado.Biceps_Fin:
                        if (palabraDetectada == "fin")
                        {
                            estado = Estado.Fin_Entreno;
                            Dispatcher.Invoke(() => { GridFinSerie.Visibility = Visibility.Collapsed; });
                        }
                        else if (palabraDetectada == "ejercicio")
                        {
                            estado = Estado.Select_Ej;
                            Dispatcher.Invoke(() => {
                                GridFinSerie.Visibility = Visibility.Collapsed;
                                GridSeleccionEj.Visibility = Visibility.Visible;
                            });
                        }
                        else if (palabraDetectada == "preparado")
                        {
                            repeticiones = 0; // Reseteamos reps

                            if (ejercicio_actual == Ejercicio.biceps)
                            {
                                estado = Estado.Inicio_Biceps;
                                Dispatcher.Invoke(() => {
                                    GridFinSerie.Visibility = Visibility.Collapsed;
                                    GridCronometro.Visibility = Visibility.Visible;
                                    GridBicepsPose1.Visibility = Visibility.Visible;
                                    txtRepeticionesB_Copiar.Text = "0";
                                });
                            }
                            else if (ejercicio_actual == Ejercicio.sentadilla)
                            {
                                estado = Estado.Inicio_Sentadilla;
                                Dispatcher.Invoke(() => {
                                    GridFinSerie.Visibility = Visibility.Collapsed;
                                    GridCronometro.Visibility = Visibility.Visible;
                                    GridSentadillaPose1.Visibility = Visibility.Visible;
                                    txtRepeticionesB_Copiar1.Text = "0";
                                });
                            }
                            cronometroInterno.Restart();
                            timerUI.Start();
                        }
                        else if (palabraDetectada == "peso")
                        {
                            estado = Estado.Select_Peso;
                            Dispatcher.Invoke(() => {
                                GridFinSerie.Visibility = Visibility.Collapsed;
                                GridSeleccionPeso.Visibility = Visibility.Visible;
                            });
                        }
                        break;

                    case Estado.Fin_Entreno:
                        //secuencia final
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