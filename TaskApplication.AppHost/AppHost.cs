var builder = DistributedApplication.CreateBuilder(args);

var api = builder.AddProject<Projects.TaskApplication_Server>("taskapplication-server");

var angular = builder.AddExecutable("taskapplication-client", "npm", "../taskapplication.client", "start")
    .WithHttpEndpoint(env: "DEV_SERVER_PORT", port: 4200)
    .WithExternalHttpEndpoints();

builder.Build().Run();
