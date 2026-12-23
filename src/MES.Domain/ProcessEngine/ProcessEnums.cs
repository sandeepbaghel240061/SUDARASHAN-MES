namespace MES.Domain.ProcessEngine;

/// <summary>Life cycle of a process version. Only released versions can run.</summary>
public enum ProcessVersionStatus
{
    /// <summary>Being designed; can be changed, simulated and debugged, but not started.</summary>
    Draft = 1,
    /// <summary>Deployed: frozen and can be started. One released version is the active one.</summary>
    Released = 2,
    /// <summary>No longer started; running instances finish on it.</summary>
    Retired = 3,
}

public enum ProcessInstanceStatus
{
    /// <summary>Steps are being executed.</summary>
    Running = 1,
    /// <summary>Every path waits: for a person (approval, scan, input), a timer, an event or a subprocess.</summary>
    Waiting = 2,
    Completed = 3,
    /// <summary>A step failed and no error path or exception handler took over. Can be retried.</summary>
    Failed = 4,
    Cancelled = 5,
    /// <summary>Stopped by an administrator; nothing runs until it is resumed.</summary>
    Suspended = 6,
}

/// <summary>What a waiting step waits for.</summary>
public enum ProcessTaskKind
{
    /// <summary>A person approves or rejects.</summary>
    Approval = 1,
    /// <summary>A person enters or scans a value (barcode, QR code, RFID tag, operator badge, free input).</summary>
    Input = 2,
    /// <summary>A point in time (delay, timer, retry after a failure, polling a machine signal).</summary>
    Timer = 3,
    /// <summary>A named event with a correlation key, published by another module or through the API.</summary>
    Event = 4,
    /// <summary>A child process instance must finish.</summary>
    Subprocess = 5,
}

public enum ProcessTaskStatus
{
    Open = 1,
    Completed = 2,
    Cancelled = 3,
}

public enum ProcessVariableType
{
    Text = 1,
    Number = 2,
    Boolean = 3,
    DateTime = 4,
}

/// <summary>Where a process variable comes from and goes to.</summary>
public enum ProcessVariableDirection
{
    /// <summary>Given when the process starts (required inputs must be given).</summary>
    Input = 1,
    /// <summary>Returned when the process ends (and copied back to a parent process).</summary>
    Output = 2,
    /// <summary>Both input and output.</summary>
    InputOutput = 3,
    /// <summary>Internal working variable.</summary>
    Local = 4,
}

public enum ProcessStepOutcome
{
    Completed = 1,
    /// <summary>The step started to wait (a task was opened).</summary>
    Waiting = 2,
    Failed = 3,
    /// <summary>The step failed and will be tried again.</summary>
    Retrying = 4,
    /// <summary>The step failed and the error path or the exception handler took over.</summary>
    Handled = 5,
    /// <summary>A breakpoint stopped a debug run before the step.</summary>
    Breakpoint = 6,
}

public enum ProcessTriggerKind
{
    /// <summary>Starts the process at a fixed interval or at a time of day.</summary>
    Schedule = 1,
    /// <summary>Starts the process when a named event is published (optionally only when a condition holds).</summary>
    Event = 2,
}
