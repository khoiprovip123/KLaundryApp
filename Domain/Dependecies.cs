using Domain.EventBus;
using Domain.EventHandlers;
using Domain.Events;
using Domain.Interfaces;
using Domain.Service;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Domain
{
    public static class Dependencies
    {
        public static void ConfigureDomainServices(this IServiceCollection services, IConfiguration? configuration = null)
        {
            services.AddScoped<IPartnerService, PartnerService>();
            services.AddScoped<ICompanyService, CompanyService>();
            services.AddScoped<IIRSequenceService, IRSequenceService>();
            services.AddScoped<IServiceService, ServiceService>();
            services.AddScoped<IPermissionGroupService, PermissionGroupService>();
            services.AddScoped<IOrderService, OrderService>();
            services.AddScoped<IPaymentService, PaymentService>();
            services.AddScoped<IPrintTemplateService, PrintTemplateService>();
            services.AddScoped<IPaymentOrderService, PaymentOrderService>();

            // Đăng ký WorkContext để quản lý IServiceProvider và ICurrentUser
            services.AddScoped<IWorkContext, WorkContext>();

            // ─── Kafka EventBus ───────────────────────────────────────────────────
            services.AddKafkaEventBus(registry =>
            {
                // Đăng ký tất cả event types cần xử lý.
                // Thêm dòng registry.Register<XxxEvent>() khi có event mới.
                registry.Register<UserCreatedEvent>();
            });
        }

        /// <summary>
        /// Extension method đăng ký toàn bộ Kafka EventBus infrastructure:
        /// Registry, Dispatcher, Producer (IEventBus), Consumer (BackgroundService) và Handlers.
        /// </summary>
        private static IServiceCollection AddKafkaEventBus(
            this IServiceCollection services,
            Action<KafkaEventRegistry> configureRegistry)
        {
            // 1. Registry - Singleton: bảng ánh xạ EventName -> Type, không thay đổi sau startup
            var registry = new KafkaEventRegistry();
            configureRegistry(registry);
            services.AddSingleton(registry);

            // 2. EventDispatcher - Singleton: tạo scope bên trong mỗi lần dispatch
            services.AddSingleton<EventDispatcher>();

            // 3. IEventBus (Producer) - Singleton: IProducer của Confluent.Kafka là thread-safe
            services.AddSingleton<IEventBus, KafkaEventBus>();

            // 4. Consumer - BackgroundService chạy suốt vòng đời app
            services.AddHostedService<KafkaConsumerService>();

            // 5. Handlers - Scoped để có thể inject DbContext, repository, v.v.
            services.AddScoped<IEventHandler<UserCreatedEvent>, UserCreatedEventHandler>();
            // TODO: đăng ký handler mới ở đây khi thêm event mới

            return services;
        }
    }
}
