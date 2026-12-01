using NetAF.Commands;
using NetAF.Extensions;
using NetAF.Logic;
using NetAF.Rendering;
using NetAF.Targets.Markup;
using NetAF.Targets.Markup.Rendering;
using SSHammerhead.Assets.Regions.Ship.Items;
using SSHammerhead.Assets.Regions.Ship.Items.Casettes;
using System.Windows.Threading;

namespace SSHammerhead.WPF.Frames
{
    /// <summary>
    /// Provides a frame for displaying the radio.
    /// </summary>
    /// <param name="builder">A builder to use for the string layout.</param>
    /// <param name="contextualCommands">The contextual commands to display.</param>
    /// <param name="dispatcher">The dispatcher to use for updating the frame.</param>
    internal class MarkupRadioFrame(MarkupBuilder builder, CommandHelp[] contextualCommands, Dispatcher dispatcher) : IUpdatableFrame
    {
        #region Fields

        private int count = 0;
        private Timer? timer;
        private TimerCallback? timerCallback;
        private TimeSpan updateFrequency = TimeSpan.FromMilliseconds(500);
        private Casette? currentCasette;
        private string[]? visuals = [];

        #endregion

        #region Methods

        private void UpdateFrame(object? state)
        {
            if (!Radio.IsPlaying(GameExecutor.ExecutingGame))
            {
                count = 0;
                return;
            }

            if (count < visuals?.Length - 1)
                count++;
            else
                count = 0;

            Updated?.Invoke(this, this);
        }

        #endregion

        #region Implementation of IFrame

        /// <inheritdoc/>
        public string ToPresentableString()
        {
            return builder.ToString();
        }

        #endregion

        #region Implementation of IUpdatableFrame

        /// <inheritdoc/>
        public event EventHandler<IFrame>? Updated;

        /// <inheritdoc/>
        public event EventHandler<IFrame>? Finished;

        /// <inheritdoc/>
        public void Render(IFramePresenter presenter)
        {
            builder.Clear();

            var currentSong = Radio.IsPlaying(GameExecutor.ExecutingGame) ? Radio.NowPlaying(GameExecutor.ExecutingGame).ToString() : "Off";

            builder.Heading("Radio", HeadingLevel.H1);

            builder.Heading("Now Playing", HeadingLevel.H3);
            builder.WriteLine(currentSong);
            builder.Newline();

            var loadedCasette = Radio.GetCurrentlyLoadedCasette(GameExecutor.ExecutingGame);

            if (currentCasette != loadedCasette)
                visuals = null;

            if (visuals == null)
            {
                visuals =
                [
                    MarkupAdapter.ConvertGridVisualBuilderToMarkupString(Radio.GetVisual(GameExecutor.ExecutingGame, CasetteVariation.Zero)),
                    MarkupAdapter.ConvertGridVisualBuilderToMarkupString(Radio.GetVisual(GameExecutor.ExecutingGame, CasetteVariation.One)),
                    MarkupAdapter.ConvertGridVisualBuilderToMarkupString(Radio.GetVisual(GameExecutor.ExecutingGame, CasetteVariation.Two)),
                    MarkupAdapter.ConvertGridVisualBuilderToMarkupString(Radio.GetVisual(GameExecutor.ExecutingGame, CasetteVariation.Three)),
                ];
            }

            currentCasette = loadedCasette;

            var visualAsMarkup = visuals[count];

            builder.Raw(visualAsMarkup);

            builder.Newline();

            var tracklist = $"{string.Join(", ", loadedCasette.Info.Songs.Select(x => x.Name))}.";

            builder.Heading("Tracklist", HeadingLevel.H3);
            builder.WriteLine(tracklist);
            builder.Newline();

            var bold = new TextStyle(Bold: true);

            if (contextualCommands.Length > 0)
            {
                builder.Heading("Commands", HeadingLevel.H2);

                for (var index = 0; index < contextualCommands.Length; index++)
                {
                    var contextualCommand = contextualCommands[index];
                    builder.Write(contextualCommand.DisplayCommand, bold);
                    builder.WriteLine($" - {contextualCommand.Description.EnsureFinishedSentence()}");
                }
            }

            dispatcher?.Invoke(() =>
            {
                if (presenter is IUpdatableFramePresenter updatablePresenter)
                    updatablePresenter.PresentUpdate(ToString());
                else
                    presenter.Present(ToString());
            });
        }

        /// <inheritdoc/>
        public void Start()
        {
            Stop();

            timerCallback = new TimerCallback(UpdateFrame);
            timer = new Timer(timerCallback, null, updateFrequency, updateFrequency);
        }

        /// <inheritdoc/>
        public void Stop()
        {
            timer?.Change(Timeout.Infinite, Timeout.Infinite);
            timer?.Dispose();
            timer = null;
        }

        #endregion
    }
}
