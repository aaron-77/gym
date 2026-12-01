using BL.Email;
using DataAccess.EntityFramework;
using DTO.Dtos;
using Microsoft.EntityFrameworkCore;
using Quartz;

namespace BL.BackGroundWork.Jobs
{
    public class RemaindersAppoinments : IJob
    {
        private readonly FitnessCenterDbContext _db;
        private readonly IEmailSender _emailSender;

        public RemaindersAppoinments(FitnessCenterDbContext dbP, IEmailSender emailSender)
        {
            _db = dbP;
            _emailSender = emailSender;
        }

        public async Task Execute(IJobExecutionContext context)
        {
            try
            {
                var usuariosParaNotificar = await _db.correosSP
                    .FromSqlInterpolated($@"sp_consultarUsuariosProximosAcita")
                    .ToListAsync(context.CancellationToken);

                foreach (var usuarioANotificar in usuariosParaNotificar)
                {
                    var emailMessage = new EmailMessage
                    {
                        ToName = usuarioANotificar.correo,
                        ToEmail = usuarioANotificar.correo,
                        Subject = "¡Te toca cita!",
                        Body = $"<p>Recuerda acudir a tu cita el día {usuarioANotificar.fechaCita}.</p>",
                        IsHtml = true
                    };

                    await _emailSender.SendAsync(emailMessage, context.CancellationToken);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
            }
        }
    }
}
