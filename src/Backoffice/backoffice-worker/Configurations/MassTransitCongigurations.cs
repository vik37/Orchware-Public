using MassTransit;

namespace backoffice_worker.Configurations;

public static class MassTransitCongigurations
{
	public static IServiceCollection AddMassTransitRegistration(this IServiceCollection services, IConfiguration configuration)
	{
		var rabbitSettings = configuration.GetSection("RabbitMQSettings").Get<RabbitMQSettings>();

		if (rabbitSettings == null)
		{
			throw new InvalidOperationException("RabbitMQSettings section not found in configuration.");
		}

		services.AddMassTransit(cf =>
		{

			cf.UsingRabbitMq((context, conf) =>
			{
				conf.Host(rabbitSettings.Host, rabbitSettings.Port, rabbitSettings.VHost, host =>
				{
					host.Username(rabbitSettings.Username);
					host.Password(rabbitSettings.Password);
				});

			});
		});

		return services;
	}
}

