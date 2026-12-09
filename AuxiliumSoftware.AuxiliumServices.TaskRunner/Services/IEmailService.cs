using System;
using System.Collections.Generic;
using System.Text;

namespace AuxiliumSoftware.AuxiliumServices.TaskRunner.Services
{
    public interface IEmailService
    {
        Task SendAsync(string to, string subject, string htmlBody, string txtBody,
            string? cc = null, string? bcc = null,
            CancellationToken cancellationToken = default);
    }
}
