# Aspire.Hosting.AWS library

Provides extension methods and resources definition for an Aspire AppHost to configure the AWS SDK for .NET and AWS application resources.

## Features

* [Provisioning application resources with AWS CloudFormation](#provisioning-application-resources-with-aws-cloudformation)
* [Importing existing AWS resources](#importing-existing-aws-resources)
* [Provisioning application resources with AWS CDK](#provisioning-application-resources-with-aws-cdk)
* [Integrating AWS Lambda Local Development](#integrating-aws-lambda-local-development)
* [Deployment to AWS (Preview)](#deployment-to-aws-preview)
* [Integrating Amazon DynamoDB Local](#integrating-amazon-dynamodb-local)
* [Local Development with AgentCore (Experimental)](#local-development-with-agentcore-experimental)
* [Using a Node.js (TypeScript) AppHost](#using-a-nodejs-typescript-apphost)

## Prerequisites

- Aspire 17 and .NET 10
- [Configure AWS credentials](https://docs.aws.amazon.com/cli/latest/userguide/cli-configure-files.html)
- [Node.js](https://nodejs.org) _(AWS CDK only)_

## Install the package

In your AppHost project, install the `Aspire.Hosting.AWS` library with [NuGet](https://www.nuget.org):

```dotnetcli
dotnet add package Aspire.Hosting.AWS
```

The examples add .NET projects with Aspire's `AddDotnetProject`, which takes the path to the project folder or `.csproj` file. The AWS extension methods also still accept projects added with the obsolete `AddProject<T>`.

## Configuring the AWS SDK for .NET

The AWS profile and region the SDK should use can be configured using the `AddAWSSDKConfig` method.
The following example creates a config using the dev profile from the `~/.aws/credentials` file and points the SDK to the
`us-west-2` region.

```csharp
var awsConfig = builder.AddAWSSDKConfig()
                        .WithProfile("dev")
                        .WithRegion(RegionEndpoint.USWest2);
```

The configuration can be attached to projects using the `WithReference` method. This will set the `AWS_PROFILE` and `AWS_REGION`
environment variables on the project to the profile and region configured by the `AddAWSSDKConfig` method. SDK service clients created in the
project without explicitly setting the credentials and region will pick up these environment variables and use them
to configure the service client.

```csharp
builder.AddDotnetProject("Frontend", "../Frontend")
        .WithReference(awsConfig)
```

If a project has a reference to an AWS resource like the AWS CloudFormation resources that have an AWS SDK configuration
the project will infer the AWS SDK configuration from the AWS resource. For example if you call the `WithReference` passing
in the CloudFormation resource then a second `WithReference` call passing in the AWS SDK configuration is not necessary.

## Provisioning application resources with AWS CloudFormation

AWS application resources like Amazon DynamoDB tables or Amazon Simple Queue Service (SQS) queues can be provisioned during AppHost
startup using a CloudFormation template.

In the AppHost project create either a JSON or YAML CloudFormation template. Here is an example template called `app-resources.template` that creates a queue and topic.
```json
{
    "AWSTemplateFormatVersion" : "2010-09-09",
    "Parameters" : {
        "DefaultVisibilityTimeout" : {
            "Type" : "Number",
            "Description" : "The default visibility timeout for messages in SQS queue."
        }
    },
    "Resources" : {
        "ChatMessagesQueue" : {
            "Type" : "AWS::SQS::Queue",
            "Properties" : {
                "VisibilityTimeout" : { "Ref" : "DefaultVisibilityTimeout" }
            }
        },
        "ChatTopic" : {
            "Type" : "AWS::SNS::Topic",
            "Properties" : {
                "Subscription" : [
                    { "Protocol" : "sqs", "Endpoint" : { "Fn::GetAtt" : [ "ChatMessagesQueue", "Arn" ] } }
                ]
            }
        }
    },
    "Outputs" : {
        "ChatMessagesQueueUrl" : {
            "Value" : { "Ref" : "ChatMessagesQueue" }
        },
        "ChatTopicArn" : {
            "Value" : { "Ref" : "ChatTopic" }
        }
    }
}
```

In the AppHost the `AddAWSCloudFormationTemplate` method is used to register the CloudFormation resource. The first parameter,
which is the Aspire resource name, is used as the CloudFormation stack name when the `stackName` parameter is not set.
If the template defines parameters the value can be provided using
the `WithParameter` method. To configure what AWS account and region to deploy the CloudFormation stack,
the `WithReference` method is used to associate a SDK configuration.

```csharp
var awsResources = builder.AddAWSCloudFormationTemplate("AspireSampleDevResources", "app-resources.template")
                          .WithParameter("DefaultVisibilityTimeout", "30")
                          .WithReference(awsConfig);
```

You can also add custom tags to the CloudFormation stack using the `WithTag` method:

```csharp
var awsResources = builder.AddAWSCloudFormationTemplate("AspireSampleDevResources", "app-resources.template")
                          .WithParameter("DefaultVisibilityTimeout", "30")
                          .WithReference(awsConfig)
                          .WithTag("Environment", "Development")
                          .WithTag("Project", "AspireSample")
                          .WithTag("Owner", "DotNetTeam");
```

The outputs of a CloudFormation stack can be associated to a project using the `WithReference` method.

```csharp
builder.AddDotnetProject("Frontend", "../Frontend")
       .WithReference(awsResources);
```

The output parameters from the CloudFormation stack can be found in the `IConfiguration` under the `AWS:Resources` config section. The config section
can be changed by setting the `configSection` parameter of the `WithReference` method associating the CloudFormation stack to the project.

```csharp
var chatTopicArn = builder.Configuration["AWS:Resources:ChatTopicArn"];
```

Alternatively a single CloudFormation stack output parameter can be assigned to an environment variable using the `GetOutput` method.

```csharp
builder.AddDotnetProject("Frontend", "../Frontend")
       .WithEnvironment("ChatTopicArnEnv", awsResources.GetOutput("ChatTopicArn"))
```

## Importing existing AWS resources

To import AWS resources that were created by a CloudFormation stack outside the AppHost the `AddAWSCloudFormationStack` method can be used.
It will associate the outputs of the CloudFormation stack the same as the provisioning method `AddAWSCloudFormationTemplate`.

```csharp
var awsResources = builder.AddAWSCloudFormationStack("ExistingStackName")
                          .WithReference(awsConfig);

builder.AddDotnetProject("Frontend", "../Frontend")
       .WithReference(awsResources);
```

## Provisioning application resources with AWS CDK

Adding [AWS CDK](https://aws.amazon.com/cdk/) to the AppHost makes it possible to provision AWS resources using code. Under the hood AWS CDK is using CloudFormation to create the resources in AWS.

In the AppHost the `AddAWSCDK` methods is used to create a CDK Resources which will hold the constructs for describing the AWS resources.

A number of methods are available to add common resources to the AppHost like S3 Buckets, DynamoDB Tables, SQS Queues, SNS Topics, Kinesis Streams and Cognito User Pools. These resources can be added either the CDK resource or a dedicated stack that can be created.

```csharp
var stack = builder.AddAWSCDKStack("Stack");
var bucket = stack.AddS3Bucket("Bucket");

builder.AddDotnetProject("Frontend", "../Frontend")
       .WithReference(bucket);
```

Constructs that must be part of the same stack as the resources produced by an AWS CDK deployment environment can be added through the environment's stack view:

```csharp
var aws = builder.AddAWSCDKEnvironment(
    "MyApp",
    CDKDefaultsProviderFactory.Preview_V1);

var queue = aws.UseDeploymentStack().AddSQSQueue("Queue");

builder.AddProject<Projects.Worker>("Worker")
    .WithReference(queue);
```

The environment and the added constructs synthesize as one deployment stack. During local run, that stack is provisioned independently using the physical name `MyApp-local`; pass a different name to `UseDeploymentStack(runStackName)` when needed. A queue reference grants the deployed workload permission to send and consume messages in addition to providing the queue URL. Other supported construct references apply their corresponding CDK grants.

Resources created with these methods can be directly referenced by project resources and common properties like resource names, ARNs or URLs will be made available as configuration environment variables. The default config section will be `AWS:Resources`

Alternative constructs can be created in free form using the `AddConstruct` methods. These constructs can be references with the `WithReference` method and need to be provided with a property selector and an output name. This will make this property available as configuration environment variable

```csharp
var stack = builder.AddAWSCDKStack("Stack");
var constuct = stack.AddConstruct("Construct", scope => new CustomConstruct(scope, "Construct"));

builder.AddDotnetProject("Frontend", "../Frontend")
       .WithReference(construct, c => c.Url, "Url");
```

## Integrating AWS Lambda Local Development

You can develop and test AWS Lambda functions locally within your Aspire application. This enables testing Lambda functions alongside other application resources during development.

### Adding Lambda Functions

To add a Lambda function to your Aspire AppHost, use the `AddAWSLambdaFunction` method. The method supports both executable Lambda functions and class library Lambda functions:

```csharp
var awsConfig = builder.AddAWSSDKConfig()
                        .WithProfile("default")
                        .WithRegion(RegionEndpoint.USWest2);

// Add an executable Lambda function
builder.AddAWSLambdaFunction<Projects.ExecutableLambdaFunction>(
    "MyLambdaFunction", 
    lambdaHandler: "ExecutableLambdaFunction")
    .WithReference(awsConfig);

// Add a class library Lambda function
builder.AddAWSLambdaFunction<Projects.ClassLibraryLambdaFunction>(
    "MyLambdaFunction", 
    lambdaHandler: "ClassLibraryLambdaFunction::ClassLibraryLambdaFunction.Function::FunctionHandler")
    .WithReference(awsConfig);

```

`AddAWSLambdaFunction` uses the generated `Projects.*` type for the Lambda project. If your AppHost uses `Microsoft.NET.Sdk` rather than the obsolete `Aspire.AppHost.Sdk`, the Lambda project reference must opt in to generating that type:

```xml
<ProjectReference Include="..\MyFunction\MyFunction.csproj" IsAspireProjectResource="true" ReferenceOutputAssembly="false" SkipGetTargetFrameworkProperties="true" ExcludeAssets="all" Private="false" />
```

Class library Lambda projects referenced this way report warning `ASPIRE004`, which can be suppressed.

The lambdaHandler parameter specifies the Lambda handler in different formats depending on the project type:

- For executable projects: specify the assembly name.
- For class library projects: use the format `{assembly}::{type}::{method}`.

### Amazon Lambda Test Tool Automatic Installation
When adding Lambda functions to your Aspire application, the integration automatically manages the installation and updates of the [`Amazon.Lambda.TestTool`](https://github.com/aws/aws-lambda-dotnet/tree/master/Tools/LambdaTestTool-v2). This tool is needed for local Lambda function emulation.

You can customize the tool installation behavior by calling `AddAWSLambdaServiceEmulator` before any `AddAWSLambdaFunction` calls:

```csharp
builder.AddAWSLambdaServiceEmulator(new LambdaEmulatorOptions
{
    DisableAutoInstall = false,
    OverrideMinimumInstallVersion = "0.1.0",
    AllowDowngrade = false
});

// Add Lambda functions after configuring the emulator
var function = builder.AddAWSLambdaFunction<Projects.MyFunction>("MyFunction", "MyFunction");
```

The `LambdaEmulatorOptions` provide the following customization:

- `DisableAutoInstall`: When set to `true`, it prevents the automatic installation or update of the Lambda Test Tool.
- `OverrideMinimumInstallVersion`: Allows you to specify a minimum version of the Lambda Test Tool to be installed. If a newer version is already installed, it will be used unless `AllowDowngrade` is set to `true`.
- `AllowDowngrade`: If set to `true`, it permits downgrading to an older version of the Lambda Test Tool when the specified version is older than the currently installed version.

### API Gateway Local Emulation

To add an API Gateaway emulator to your Aspire AppHost, use the `AddAWSAPIGatewayEmulator` method. 

```csharp
// Add Lambda functions
var rootWebFunction = builder.AddAWSLambdaFunction<Projects.WebApiLambdaFunction>(
    "RootLambdaFunction", 
    lambdaHandler: "WebApiLambdaFunction");

var addFunction = builder.AddAWSLambdaFunction<Projects.WebAddLambdaFunction>(
    "AddLambdaFunction", 
    lambdaHandler: "WebAddLambdaFunction");

// Configure API Gateway emulator
builder.AddAWSAPIGatewayEmulator("APIGatewayEmulator", APIGatewayType.HttpV2)
    .WithReference(rootWebFunction, Method.Get, "/")
    .WithReference(addFunction, Method.Get, "/add/{x}/{y}");
```

The `AddAWSAPIGatewayEmulator` method requires:

- A name for the emulator resource
- The API Gateway type (`Rest`, `HttpV1`, or `HttpV2` )

Use the `WithReference` method to connect Lambda functions to HTTP routes, specifying:

- The Lambda function resource
- The HTTP method
- The route pattern

#### Wildcard Paths
The API Gateway emulator supports the use of wildcard path. To define a wildcard path, you can use the `{proxy+}` syntax in the route pattern.

Here's an example of how to set up an API Gateway emulator with a wildcard path:

```csharp
// Add an ASP.NET Core Lambda function
var aspNetCoreLambdaFunction = builder.AddAWSLambdaFunction<Projects.AWSServerless>("Resource", "AWSServerless");

// Configure the API Gateway emulator
builder.AddAWSAPIGatewayEmulator("APIGatewayEmulator", APIGatewayType.Rest)
    .WithReference(aspNetCoreLambdaFunction, Method.Any, "/")
    .WithReference(aspNetCoreLambdaFunction, Method.Any, "/{proxy+}");

```

In this example, the first `WithReference` call maps the root path (`/`) to the ASP.NET Core Lambda function. The second `WithReference` call maps the wildcard path (`/{proxy+}`) to the same Lambda function.

The `{proxy+}` syntax captures the entire remaining part of the URL path and passes it as a parameter to the Lambda function.

By combining the [ASP.NET Core bridge library](https://github.com/aws/aws-lambda-dotnet/blob/master/Libraries/src/Amazon.Lambda.AspNetCoreServer/README.md) and the API Gateway emulator with wildcard paths, you can easily develop and test your serverless ASP.NET Core applications locally, providing a seamless experience between local development and deployment to AWS Lambda.

## Deployment to AWS (Preview)

> **Note**: This feature is currently in preview and subject to change based on feedback. We encourage you to try it out and share your feedback!

The AWS deployment feature for Aspire enables you to deploy your Aspire applications directly to AWS. The deployment system transforms your Aspire AppHost resources into AWS CDK constructs, which are then synthesized into CloudFormation templates and deployed to your AWS account. This provides a seamless path from local development to cloud deployment.

For comprehensive documentation including advanced scenarios, implementation details, and architectural guidance, see the [Deployment Design Document](../../docs/deployment-design.md).

### Prerequisites

Before deploying to AWS, ensure you have:

* **Node.js 22.x** - Required for AWS CDK, which the deployment system uses to generate CloudFormation templates
* **AWS CDK** installed globally: `npm install -g aws-cdk` (version 2.1148.2 or later; older CLIs cannot read the output of the CDK library this package uses)
* **AWS CDK Bootstrap** - Must be run on your target AWS account and region before first deployment: `cdk bootstrap aws://ACCOUNT-NUMBER/REGION`

The deployment system leverages AWS CDK to transform your Aspire resources into cloud infrastructure, which requires Node.js and the CDK CLI to be available in your environment.

### Getting Started

Add an AWS CDK environment to your AppHost to enable deployment:

```csharp
// Add to opt-in to using the preview publish/deployment APIs.
#pragma warning disable ASPIREAWSPUBLISHERS001

var builder = DistributedApplication.CreateBuilder(args);

// Add AWS CDK environment
builder.AddAWSCDKEnvironment(
    name: "MyApp",
    cdkDefaultsProviderFactory: CDKDefaultsProviderFactory.Preview_V1
);

// Add your resources
var webApp = builder.AddDotnetProject("webapp", "../WebApp");

builder.Build().Run();
```

The `name` parameter identifies your application stack in AWS, and the `cdkDefaultsProviderFactory` parameter specifies which version of default behaviors to use (currently `Preview_V1` for the preview release).

**Deploying Your Application:**

To deploy your application to AWS, use the Aspire CLI:

* **`aspire publish`** - Transforms your Aspire resources into AWS CDK constructs and synthesizes them into a `cdk.out` directory containing CloudFormation templates
* **`aspire deploy`** - Runs the publish step and then uses the AWS CDK CLI to deploy the `cdk.out` directory to your AWS account

The deployment process will prompt you for AWS credentials and region if not already configured.

### Basic Workflows

#### Automatic Resource Mapping

By default, Aspire resources are automatically mapped to appropriate AWS services based on their type:

```csharp
// Add to opt-in to using the preview publish/deployment APIs.
#pragma warning disable ASPIREAWSPUBLISHERS001

var builder = DistributedApplication.CreateBuilder(args);

builder.AddAWSCDKEnvironment(
    name: "MyApp",
    cdkDefaultsProviderFactory: CDKDefaultsProviderFactory.Preview_V1
);

// Web projects automatically deploy to ECS Fargate Express
var webApp = builder.AddDotnetProject("webapp", "../WebApp");

// Lambda functions automatically deploy to AWS Lambda
var function = builder.AddAWSLambdaFunction<Projects.MyFunction>("function", "<lambda-function-handler>");

// Redis automatically deploys to ElastiCache
var cache = builder.AddRedis("cache");

builder.Build().Run();
```

The deployment system analyzes each resource and selects the most appropriate AWS service automatically. You don't need to specify deployment targets unless you want to customize the defaults.

#### Customizing Deployment Targets

You can override the default deployment target for any resource using Publish extension methods:

```csharp
// Add to opt-in to using the preview publish/deployment APIs.
#pragma warning disable ASPIREAWSPUBLISHERS001

var builder = DistributedApplication.CreateBuilder(args);

builder.AddAWSCDKEnvironment(
    name: "MyApp",
    cdkDefaultsProviderFactory: CDKDefaultsProviderFactory.Preview_V1
);

// Deploy web app with Application Load Balancer instead of default Express service
var webApp = builder.AddDotnetProject("webapp", "../WebApp")
    .PublishAsECSFargateServiceWithALB();

builder.Build().Run();
```

Each Publish method allows you to customize the AWS service configuration through callbacks that modify CDK construct properties. See the [Deployment Design Document](../../docs/deployment-design.md) for details on available Publish methods and customization options.

#### Connecting Resources

Use `WithReference()` to connect resources - the deployment system automatically configures all necessary connectivity:

```csharp
var builder = DistributedApplication.CreateBuilder(args);

builder.AddAWSCDKEnvironment(
    name: "MyApp",
    cdkDefaultsProviderFactory: CDKDefaultsProviderFactory.Preview_V1
);

var cache = builder.AddRedis("cache");

// Connect the web app to the cache
var webApp = builder.AddDotnetProject("webapp", "../WebApp")
    .WithReference(cache);

builder.Build().Run();
```

When resources are connected with `WithReference()`, the system automatically:
* Configures environment variables with connection strings and endpoints
* Attaches resources to the same VPC when required (e.g., for ElastiCache)
* Sets up security groups to allow network access between resources

Your application code can access the referenced resource using the standard Aspire configuration patterns - no AWS-specific code required.

### Advanced Scenarios

For advanced deployment scenarios and comprehensive implementation details, see the [Deployment Design Document](../../docs/deployment-design.md). The design document covers:

- **[Custom CDK Stacks](../.../../docs/deployment-design.md#custom-cdk-stacks)**: Define your own infrastructure alongside Aspire resources, override default constructs (VPC, ECS Cluster, etc.), and integrate with existing AWS infrastructure
- **[CDK Props and Callbacks](../../docs/deployment-design.md#cdk-props-and-construct-callbacks)**: Customize CDK construct properties and behavior through configuration callbacks
- **[CDKDefaultsProvider System](../../docs/deployment-design.md#cdkdefaultsprovider-system)**: Control default values and behaviors with versioned providers, allowing you to opt-in to breaking changes when ready
- **[Adding New Publish Targets](../../docs/deployment-design.md#adding-new-publish-targets)**: Extend the deployment system to support additional AWS services or alternative deployment options

The design document provides detailed examples and implementation guidance for these advanced use cases, enabling you to customize deployments for production workloads.

## Integrating Amazon DynamoDB Local

Amazon DynamoDB provides a [local version of DynamoDB](https://docs.aws.amazon.com/amazondynamodb/latest/developerguide/DynamoDBLocalHistory.html) for development and testing that is distributed as a container. With version 9.1.0 of the Aspire.Hosting.AWS package, you can easily integrate the DynamoDB local container with your Aspire project. This enables seamless transition between DynamoDB Local for development and the production DynamoDB service in AWS, without requiring any code changes in your application.

To get started in the Aspire AppHost, call the `AddAWSDynamoDBLocal` method to add DynamoDB local as a resource to the Aspire application.

```csharp
var builder = DistributedApplication.CreateBuilder(args);

// Add a DynamoDB Local instance
var localDynamoDB = builder.AddAWSDynamoDBLocal("DynamoDBLocal");
```

For each .NET project in the Aspire application using DynamoDB, add a reference to the DynamoDB local resource.

```csharp
// Reference DynamoDB local in project
builder.AddDotnetProject("Frontend", "../Frontend")
   .WithReference(localDynamoDB);
```

In the .NET projects that use DynamoDB, you need to construct the DynamoDB service client from the SDK without explicitly setting the AWS Region or service endpoint. This means constructing the `AmazonDynamoDBClient` object without passing in the Region or an `AmazonDynamoDBConfig` with the `RegionEndpoint` property set. By not explicitly setting the Region, the SDK searches the environment for configuration that informs the SDK where to send the requests. The Region is set locally by the `AWS_REGION` environment variable or in your credentials profile by setting the region property. Once deployed to AWS, the compute environments set environment configuration such as the `AWS_REGION` environment variable so that the SDK knows what Region to use for the service client.

The AWS SDKs have a feature called [Service-specific endpoints](https://docs.aws.amazon.com/sdkref/latest/guide/feature-ss-endpoints.html) that allow setting an endpoint for a service via an environment variable. The `WithReference` call made on the .NET project sets the `AWS_ENDPOINT_URL_DYNAMODB` environment variable. It will be set to the DynamoDB local container that was started as part of the `AddAWSDynamoDBLocal` method.


The `AWS_ENDPOINT_URL_DYNAMODB` environment variable overrides other config settings like the `AWS_REGION` environment variable, ensuring your projects running locally use DynamoDB local. After the `AmazonDynamoDBClient` has been created pointing to DynamoDB local, all other service calls work the same as if you are going to the real DynamoDB service. No code changes are required.

### Options for DynamoDB Local

When the `AddAWSDynamoDBLocal` method is called, any data and table definitions are stored in memory by default. This means that every time the Aspire application is started, DynamoDB local is initiated with a fresh instance with no tables or data. The `AddAWSDynamoDBLocal` method takes in an optional `DynamoDBLocalOptions` object that exposes the [options](https://docs.aws.amazon.com/amazondynamodb/latest/developerguide/DynamoDBLocal.UsageNotes.html) that are available for DynamoDB local.

If you want the tables and data to persist between Aspire debug sessions, set the `LocalStorageDirectory` property on the `DynamoDBLocalOptions` object to a local folder where the data will be persisted. The `AddAWSDynamoDBLocal` method will take care of mounting the local directory to the container and configuring the DynamoDB local process to use the mount point.

## Local Development with AgentCore (Experimental)

> **Note**: This feature is behind the `ASPIREAWSAGENTCORE001` experimental flag.

The AgentCore integration provides a local development experience for agents built with the `AWS.AgentCore.Hosting` package. All emulators run as embedded in-process Kestrel servers &mdash; no Docker or separate processes required.

### Getting Started

Add the `AWS.AgentCore.Hosting` package to your agent project:

```bash
dotnet add package AWS.AgentCore.Hosting
```

Use the annotations or extension methods to define your agent. Then in your Aspire AppHost, add a reference to `Aspire.Hosting.AWS` and configure your agents:

```csharp
#pragma warning disable ASPIREAWSAGENTCORE001

var builder = DistributedApplication.CreateBuilder(args);

// Register a non-streaming agent with short-term memory
var agent = builder.AddAgentCoreRuntime("my-agent", "../MyAgent")
    .WithAgentCoreMemory();

// Register a streaming agent
builder.AddAgentCoreRuntime("my-streaming-agent", "../MyStreamingAgent")
    .WithAgentCoreStreaming()
    .WithAgentCoreMemory();

// Wire a consumer project — AWS_ENDPOINT_URL_BEDROCK_AGENTCORE is injected automatically
builder.AddDotnetProject("ChatUI", "../MyChatUI")
    .WithReference(agent);

builder.Build().Run();
```

### Features

| Method | Description |
|--------|-------------|
| `AddAgentCoreRuntime(name, projectPath)` | Registers an agent with embedded runtime and chat emulators. `AddAgentCoreRuntime<TProject>(name)` is also available for projects referenced from the AppHost. |
| `.WithAgentCoreStreaming()` | Enables SSE streaming mode for the chat app |
| `.WithAgentCoreMemory()` | Enables AgentCore memory: a short-term memory emulator locally, and a provisioned AgentCore Memory resource on deployment |
| `.WithReference(agent)` | Injects the runtime emulator endpoint into a consumer project via `AWS_ENDPOINT_URL_BEDROCK_AGENTCORE` |

### Options

```csharp
builder.AddAgentCoreRuntime("my-agent", "../MyAgent",
    new AgentCoreLocalOptions
    {
        IncludeEmulatorLogs = true,    // Route emulator logs to the Aspire dashboard
        RuntimeEmulatorPort = 9000,    // Pin the runtime emulator port (default: OS-assigned)
        ChatAppPort = 9001,            // Pin the chat app port (default: OS-assigned)
        MemoryEmulatorPort = 9002      // Pin the memory emulator port (default: OS-assigned)
    });
```

### How It Works

When the Aspire AppHost starts, each `AddAgentCoreRuntime` call:
1. Starts an embedded **Runtime Emulator** that proxies invocations to your agent
2. Starts an embedded **Chat App** for interactive testing from the Aspire dashboard
3. Optionally starts a **Memory Emulator** for short-term memory

The Aspire dashboard shows clickable URLs for each emulator alongside your agent resource.

## Using a Node.js (TypeScript) AppHost

Aspire supports authoring the AppHost in TypeScript/Node.js instead of C#. `Aspire.Hosting.AWS` exposes its
features to a Node.js AppHost through the Aspire Type System (ATS): the Aspire CLI generates a TypeScript SDK
from the package and your `apphost.mts` calls the generated methods, which are proxied back to the .NET code.
Only the AppHost authoring language changes — the Lambda functions and AWS resources remain .NET based.

Declare the package in `aspire.config.json`:

```json
{
  "appHost": { "path": "apphost.mts", "language": "typescript/nodejs" },
  "packages": {
    "Aspire.Hosting.AWS": ""
  }
}
```

Then use the generated fluent API from `apphost.mts`:

```ts
import { createBuilder, Method, APIGatewayType } from './.aspire/modules/aspire.mjs';

const builder = await createBuilder();

const sdkConfig = await builder.addAWSSDKConfig().withRegion('us-west-2');

const dynamoDBLocal = await builder.addAWSDynamoDBLocal('DynamoDBLocal');

// Executable-model Lambda (handler is the assembly name); reference DynamoDB Local and the SDK config.
await builder
    .addAWSLambdaFunction('ToUpperFunction', './ToUpperFunctionExecutable', 'ToUpperFunctionExecutable')
    .withAWSSDKConfigReference(sdkConfig)
    .withDynamoDBLocalReference(dynamoDBLocal);

// Class-library-model Lambda (handler is "Assembly::Type::Method"), fronted by the API Gateway emulator.
const add = await builder
    .addAWSLambdaFunction('AddFunction', './CalculatorFunctions',
        'CalculatorFunctions::CalculatorFunctions.Functions::Add')
    .withAWSSDKConfigReference(sdkConfig);

await builder.addAWSAPIGatewayEmulator('APIGatewayEmulator', APIGatewayType.HttpV2)
    .withAPIGatewayLambdaReference(add, Method.Get, '/add/{x}/{y}');

await builder.build().run();
```

### Supported features and method-name differences

The generated TypeScript methods use camelCase versions of the C# method names. A few methods are exported under
**different names** in TypeScript because the C# names would collide with each other or with core Aspire (most
notably every AWS `WithReference` overload — core Aspire owns the `withReference` name in polyglot AppHosts, so
the AWS reference methods are given distinct, stable names instead).

| Feature | C# API | TypeScript (polyglot) method | Notes |
| --- | --- | --- | --- |
| AWS SDK configuration | `AddAWSSDKConfig` / `WithProfile` / `WithSdkValidation` | `addAWSSDKConfig` / `withProfile` / `withSdkValidation` | Same names (camelCase). |
| Set the region | `WithRegion(RegionEndpoint)` | `withRegion(systemName: string)` | Takes a region **string** such as `"us-west-2"` (the `RegionEndpoint` overload is C#-only). |
| Reference the SDK config | `WithReference(IAWSSDKConfig)` | **`withAWSSDKConfigReference`** | Renamed to avoid colliding with the core `withReference`. |
| DynamoDB Local | `AddAWSDynamoDBLocal` | `addAWSDynamoDBLocal` | Same name. |
| Reference DynamoDB Local | `WithReference(IResourceBuilder<DynamoDBLocalResource>)` | **`withDynamoDBLocalReference`** | Renamed to avoid colliding with the core `withReference`. |
| Add a Lambda function | `AddAWSLambdaFunction<TProject>(name, handler, options?)` | `addAWSLambdaFunction(name, projectPath, handler, options?)` | The generic type parameter is replaced by a **project path string** (the `.csproj` file or its directory). Supports both the executable and class library programming models via the handler string. |
| Lambda service emulator | `AddAWSLambdaServiceEmulator` | `addAWSLambdaServiceEmulator` | Same name. |
| API Gateway emulator | `AddAWSAPIGatewayEmulator` | `addAWSAPIGatewayEmulator` | Same name. |
| Route a Lambda via API Gateway | `WithReference(lambda, Method, path)` | **`withAPIGatewayLambdaReference`** | Renamed to avoid colliding with the core `withReference`. |
| SQS event source | `WithSQSEventSource(queueUrl, options?)` | `withSQSEventSource(queueUrl, options?)` | Only the **queue URL string** overload is exported; the CDK-construct and CloudFormation overloads are C#-only. |
| DynamoDB Streams event source | `WithDynamoDBStreamsEventSource(tableName, options?)` | `withDynamoDBStreamsEventSource(tableName, options?)` | Only the **table name string** overload is exported; the CDK-construct and CloudFormation overloads are C#-only. |

Lambda function `LogFormat` / `ApplicationLogLevel` options are passed as strings (e.g. `"JSON"`, `"DEBUG"`) from
TypeScript. A runnable end-to-end example lives in the repository's `playground/NodeAppHost` folder, and the
full design is documented in [docs/polyglot-design.md](https://github.com/aws/integrations-on-dotnet-aspire-for-aws/blob/main/docs/polyglot-design.md).

## Feedback & contributing

https://github.com/aws/integrations-on-dotnet-aspire-for-aws
