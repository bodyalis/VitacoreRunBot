using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;
using Quartz;
using Telegram.Bot;
using VitacoreRunBot.Configuration;
using VitacoreRunBot.Data;
using VitacoreRunBot.Jobs;
using VitacoreRunBot.Services;
using VitacoreRunBot.Updates;
using VitacoreRunBot.Updates.Private;
using VitacoreRunBot.Updates.Private.Handlers;
using VitacoreRunBot.Updates.Strategies;
using VitacoreRunBot.Workers;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddOptions<BotOptions>()
    .Bind(builder.Configuration.GetSection(BotOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddOptions<DatabaseOptions>()
    .Bind(builder.Configuration.GetSection(DatabaseOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

var databaseOptions = builder.Configuration.GetSection(DatabaseOptions.SectionName).Get<DatabaseOptions>() ?? new DatabaseOptions();
Validator.ValidateObject(databaseOptions, new ValidationContext(databaseOptions), validateAllProperties: true);

var connectionString = builder.Configuration.GetConnectionString("Postgres");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException("Connection string 'Postgres' is not configured.");
}

var connectionStringBuilder = new NpgsqlConnectionStringBuilder(connectionString)
{
    Pooling = true,
    MaxPoolSize = databaseOptions.MaxPoolSize,
    Timeout = databaseOptions.ConnectionTimeoutSeconds,
    CommandTimeout = databaseOptions.CommandTimeoutSeconds,
    KeepAlive = databaseOptions.KeepAliveSeconds
};

builder.Services.AddPooledDbContextFactory<BotDbContext>(options =>
{
    options.UseNpgsql(
        connectionStringBuilder.ConnectionString,
        npgsql =>
        {
            npgsql.CommandTimeout(databaseOptions.CommandTimeoutSeconds);
            npgsql.EnableRetryOnFailure(
                maxRetryCount: databaseOptions.MaxRetryCount,
                maxRetryDelay: TimeSpan.FromSeconds(databaseOptions.MaxRetryDelaySeconds),
                errorCodesToAdd: null);
        });

    options.EnableDetailedErrors(builder.Environment.IsDevelopment());
    options.EnableSensitiveDataLogging(builder.Environment.IsDevelopment() && databaseOptions.EnableSensitiveDataLogging);
});

builder.Services.AddSingleton<ITelegramBotClient>(sp =>
{
    var botOptions = sp.GetRequiredService<IOptions<BotOptions>>().Value;
    if (string.IsNullOrWhiteSpace(botOptions.Token))
    {
        throw new InvalidOperationException("Bot token is missing. Configure Bot:Token.");
    }

    return new TelegramBotClient(botOptions.Token);
});

builder.Services.AddSingleton<BotIdentityService>();
builder.Services.AddSingleton<IEventCreationSessionStore, InMemoryEventCreationSessionStore>();
builder.Services.AddSingleton<IReminderCalculator, ReminderCalculator>();
builder.Services.AddSingleton<IDateTimeInputParser, DateTimeInputParser>();
builder.Services.AddSingleton<IEventReportFormatter, EventReportFormatter>();
builder.Services.AddSingleton<IChatMigrationService, ChatMigrationService>();
builder.Services.AddSingleton<IPollVoteService, PollVoteService>();
builder.Services.AddSingleton<UpdateRouter>();

builder.Services.AddScoped<IAdminAccessService, AdminAccessService>();
builder.Services.AddScoped<IUserDirectoryService, UserDirectoryService>();
builder.Services.AddScoped<ITargetChatService, TargetChatService>();
builder.Services.AddScoped<PrivateMessageProcessor>();

builder.Services.AddScoped<IPrivateMessageHandler, SuperAdminCommandsHandler>();
builder.Services.AddScoped<IPrivateMessageHandler, HelpCommandHandler>();
builder.Services.AddScoped<IPrivateMessageHandler, EventManagementCommandHandler>();
builder.Services.AddScoped<IPrivateMessageHandler, CreateEventCommandHandler>();
builder.Services.AddScoped<IPrivateMessageHandler, EventCreationFlowHandler>();
builder.Services.AddScoped<IPrivateMessageHandler, UnknownPrivateMessageHandler>();

builder.Services.AddScoped<IUpdateStrategy, PrivateMessageUpdateStrategy>();
builder.Services.AddScoped<IUpdateStrategy, ChatRegistrationUpdateStrategy>();
builder.Services.AddScoped<IUpdateStrategy, PollAnswerUpdateStrategy>();

builder.Services.AddQuartz(quartz =>
{
    ScheduleEveryMinute<PublishJob>(quartz);
    ScheduleEveryMinute<ReminderJob>(quartz);
    ScheduleEveryMinute<CompleteJob>(quartz);
});

builder.Services.AddQuartzHostedService(options =>
{
    options.WaitForJobsToComplete = true;
});

builder.Services.AddHostedService<DbInitializerHostedService>();
builder.Services.AddHostedService<TelegramCommandsHostedService>();
builder.Services.AddHostedService<TelegramPollingWorker>();

var host = builder.Build();
host.Run();

static void ScheduleEveryMinute<TJob>(IServiceCollectionQuartzConfigurator quartz)
    where TJob : IJob
{
    var jobKey = new JobKey(typeof(TJob).Name);

    quartz.AddJob<TJob>(config => config.WithIdentity(jobKey));
    quartz.AddTrigger(trigger => trigger
        .ForJob(jobKey)
        .WithIdentity($"{typeof(TJob).Name}.trigger")
        .WithSimpleSchedule(schedule => schedule.WithIntervalInMinutes(1).RepeatForever()));
}
