using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Threading;

namespace PausaActiva.App.Views
{
    public partial class PreNotificationWindow : Window
    {
        private static readonly List<NotificationMessage> Messages = new List<NotificationMessage>
        {
            new NotificationMessage 
            { 
                Emoji = "🧘‍♂️", 
                Title = "¡Hola 👋!", 
                Text = "En breve te sugeriremos una pausa activa para cuidar tu postura y visión." 
            },
            new NotificationMessage 
            { 
                Emoji = "💪", 
                Title = "¡Momento de energía!", 
                Text = "Prepárate para recargar baterías con unos ejercicios de estiramiento." 
            },
            new NotificationMessage 
            { 
                Emoji = "🌟", 
                Title = "¡Tu salud importa!", 
                Text = "Pronto será hora de descansar la vista y relajar los músculos." 
            },
            new NotificationMessage 
            { 
                Emoji = "⚡", 
                Title = "¡Recarga tu energía!", 
                Text = "En un momento te invitaremos a tomar una pausa saludable." 
            },
            new NotificationMessage 
            { 
                Emoji = "🎯", 
                Title = "¡Cuida tu bienestar!", 
                Text = "Una pausa activa está por llegar para mejorar tu productividad." 
            },
            new NotificationMessage 
            { 
                Emoji = "✨", 
                Title = "¡Tiempo de cuidarte!", 
                Text = "Prepárate para unos minutos de ejercicios que harán la diferencia." 
            }
        };

        private static Random random = new Random();

        public PreNotificationWindow()
        {
            InitializeComponent();
            
            // Seleccionar mensaje aleatorio
            var message = Messages[random.Next(Messages.Count)];
            
            // Asignar contenido
            EmojiText.Text = message.Emoji;
            TitleText.Text = message.Title;
            MessageText.Text = message.Text;
            
            PositionBottomRight();
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private void PositionBottomRight()
        {
            this.Left = SystemParameters.WorkArea.Right - this.Width - 15;
            this.Top = SystemParameters.WorkArea.Bottom - this.Height - 15;
        }

        private class NotificationMessage
        {
            public string Emoji { get; set; }
            public string Title { get; set; }
            public string Text { get; set; }
        }
    }
}