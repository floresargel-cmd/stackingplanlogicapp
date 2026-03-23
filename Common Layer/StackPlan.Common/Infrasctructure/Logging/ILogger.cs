using System;

namespace StackPlan.Common.Infrasctructure.Logging
{
    public interface ILogger
    {
        void Info(string message, bool needToLog = false);

        void Error(string message, System.Exception ex = null);

        void Warn(string message, Exception ex = null);
    }
}
