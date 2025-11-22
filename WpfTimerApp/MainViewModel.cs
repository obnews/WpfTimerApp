using System.Windows.Input;
using System.Windows.Threading;

namespace WpfTimerApp;

public class MainViewModel : ObservableObject
{
    private readonly DispatcherTimer _timer;
    private TimeSpan _timeLeft;
    private TimeSpan _initialTime; // Stores the time set by the user
    private bool _isRunning;

    // Inputs
    private int _inputMinutes;
    private int _inputSeconds;

    // Display
    private string _displayTime = "00:00";

    public MainViewModel()
    {
        // Set up DispatcherTimer for UI thread updates
        _timer = new DispatcherTimer();
        _timer.Interval = TimeSpan.FromSeconds(1);
        _timer.Tick += Timer_Tick;

        // Default setup values
        InputMinutes = 1;
        InputSeconds = 0;
        UpdateDisplay(new TimeSpan(0, 1, 0));

        // Initialize Commands
        StartCommand = new RelayCommand(ExecuteStart, CanExecuteStart);
        PauseCommand = new RelayCommand(ExecutePause, CanExecutePause);
        ResetCommand = new RelayCommand(ExecuteReset);
        // NEW: Initialize the Toggle Command
        ToggleCommand = new RelayCommand(ExecuteToggle);
    }

    // --- Properties ---

    public RelayCommand ToggleCommand { get; }

    private void ExecuteToggle(object? parameter)
    {
        if (_isRunning)
        {
            ExecutePause(null);
        }
        else
        {
            ExecuteStart(null);
        }
    }

    private bool _isAlwaysOnTop = true; // Default to true

    public bool IsAlwaysOnTop
    {
        get => _isAlwaysOnTop;
        set
        {
            _isAlwaysOnTop = value;
            OnPropertyChanged();
        }
    }

    public int InputMinutes
    {
        get => _inputMinutes;
        set { _inputMinutes = value; OnPropertyChanged(); }
    }

    public int InputSeconds
    {
        get => _inputSeconds;
        set { _inputSeconds = value; OnPropertyChanged(); }
    }

    public string DisplayTime
    {
        get => _displayTime;
        set { _displayTime = value; OnPropertyChanged(); }
    }

    // --- Commands ---
    public RelayCommand StartCommand { get; }
    public RelayCommand PauseCommand { get; }
    public RelayCommand ResetCommand { get; }

    // --- Logic ---

    private void Timer_Tick(object? sender, EventArgs e)
    {
        if (_timeLeft.TotalSeconds > 0)
        {
            _timeLeft = _timeLeft.Subtract(TimeSpan.FromSeconds(1));
            UpdateDisplay(_timeLeft);
        }
        else
        {
            StopTimer();
            // Optional: Play a sound or show message here
        }
    }

    private void ExecuteStart(object? parameter)
    {
        // FIX:
        // We need to check if we are "Paused" (mid-way through a countdown).
        // If we are NOT paused (meaning we are at the start, or finished), 
        // we should ALWAYS reload the time from the text boxes.

        // To track "Paused" state accurately, we can simply check if 
        // _timeLeft is equal to _initialTime. If they are different, 
        // it implies we are in the middle of a countdown.

        // However, a simpler robust approach for this specific request is:
        // 1. If the timer reached 0, reload inputs.
        // 2. If the user changed inputs and we haven't started yet, reload inputs.

        // Let's simplify: 
        // If the timer is NOT running, we check if we should load new settings.
        // If the current displayed time is 0 OR if it matches the OLD initial time 
        // (meaning we hit reset recently), we load the NEW input values.

        if (!_isRunning)
        {
            // Calculate what the "New" time would be based on current text boxes
            TimeSpan inputTime = new TimeSpan(0, InputMinutes, InputSeconds);

            // If the current countdown is at 0, OR if we are currently sitting at the 
            // start of a cycle (Reset was pressed), update to the new input.
            if (_timeLeft.TotalSeconds <= 0 || _timeLeft == _initialTime)
            {
                _initialTime = inputTime;
                _timeLeft = _initialTime;
                UpdateDisplay(_timeLeft);
            }
        }

        _timer.Start();
        _isRunning = true;
    }

    private bool CanExecuteStart(object? parameter)
    {
        // Can only start if not already running
        return !_isRunning;
    }

    private void ExecutePause(object? parameter)
    {
        StopTimer();
    }

    private bool CanExecutePause(object? parameter)
    {
        return _isRunning;
    }

    private void ExecuteReset(object? parameter)
    {
        // 1. ALWAYS update the internal "Initial Time" from the text boxes first.
        // This fixes the issue: If you changed inputs to 5:00, Reset will now use 5:00.
        _initialTime = new TimeSpan(0, InputMinutes, InputSeconds);

        // 2. Set the actual countdown to this time
        _timeLeft = _initialTime;
        UpdateDisplay(_timeLeft);

        // 3. Check logic: Restart if running, just reset if paused
        if (_isRunning)
        {
            // "When timer is running press reset to restart"
            // We stop and start to reset the tick interval precision
            _timer.Stop();
            _timer.Start();
        }
        else
        {
            // "When timer is pause, press reset to reset time"
            // We ensure the timer is stopped
            _timer.Stop();
            _isRunning = false;
        }

        // Refresh buttons state
        System.Windows.Input.CommandManager.InvalidateRequerySuggested();
    }

    private void StopTimer()
    {
        _timer.Stop();
        _isRunning = false;
        // Refresh command availability
        CommandManager.InvalidateRequerySuggested();
    }

    private void UpdateDisplay(TimeSpan time)
    {
        DisplayTime = time.ToString(@"mm\:ss");
    }
}