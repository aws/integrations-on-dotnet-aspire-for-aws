## Release 2026-12-04

### Aspire.Hosting.AWS (17.0.0)
* Update to Aspire 17. Aspire.Hosting.AWS now targets net10.0 only, matching the .NET 10 minimum of Aspire 17, and depends on Aspire 17 packages
* Add DotnetProjectResource (AddDotnetProject) support alongside the existing ProjectResource APIs: an AddAgentCoreRuntime overload that takes a project path, DotnetProjectResource overloads of WithAgentCoreStreaming, WithAgentCoreMemory, PublishAsECSFargateService, PublishAsECSFargateServiceWithALB, PublishAsECSFargateExpressService and PublishAsAgentCoreRuntime, and an IResource overload on ITarballContainerImageBuilder
* Fix publish and deploy failing for Aspire parameters marked optional with AsOptional: the generated CloudFormation parameter now has an empty default, so the deploy step no longer requires a value for it
* Use the default an AppHost defines for an Aspire parameter (for example AddParameter with publishValueAsDefault) as the default of the generated CloudFormation parameter, so deploying without configuring the parameter uses it. Generated and secret defaults are not written to the template
* Update Amazon.CDK.Lib to 2.278.0 and the AWS SDK for .NET dependencies to 4.1. Deployment now requires AWS CDK CLI 2.1148.2 or later
* Fix the ECS Fargate Express Service endpoint URL having a duplicated https:// scheme, in both the deployment output and the service-discovery environment variable given to resources that reference the service

## Release 2026-11-17

### Aspire.Hosting.AWS (13.7.4)
* Verify the CDK assets bucket is owned by the current account when uploading CDK file assets during provisioning
* Update Aspire dependencies to 13.6.5 to address CVE-2026-120006 (GHSA-f7vh-h5g3-7jrh), including the transitive Microsoft.Extensions, OpenTelemetry, and MessagePack version floors it requires

## Release 2026-10-28

### Aspire.Hosting.AWS (13.7.3)
* Update AWS.AgentCore.Testing dependency to 1.0.2, which no longer exports a public Program type that caused CS0433 in consumer test projects using WebApplicationFactory<Program>

## Release 2026-08-26

### Aspire.Hosting.AWS (13.7.2)
* Fix MSB3202 build failure on macOS for class library Lambda functions with project references by canonicalizing the temp path of the generated wrapper project

## Release 2026-08-25

### Aspire.Hosting.AWS (13.7.1)
* Updated AWSSDK.S3 dependency from 4.0.102.2 to 4.0.102.4
* Updated AWSSDK.Core dependency from 4.0.101.1 to 4.0.102.1

## Release 2026-08-21

### Aspire.Hosting.AWS (13.7.0)
* Update to version Aspire 13.5
* The AddAWSLambdaFunction method now uses Aspire 13.5's new WithProjectDefaults method to configure LambdaProject subclasses with the same defaults that AddProject applies to the base Project type

## Release 2026-08-04

### Aspire.Hosting.AWS (13.6.0)
* [Breaking Change] ECS Fargate Express Service deployment now uses a TaskDefinition construct instead of the PrimaryContainer construct when generating the CDK stack. This change is required for future work of adding OpenTelemetry support where the side car container will need to be added to the TaskDefinition.
* Updated Amazon.CDK.Lib dependency from 2.235.0 to 2.262.0
* Add support for Aspire.Hosting.AWS features for Node.js based Aspire AppHost

## Release 2026-07-09

### Aspire.Hosting.AWS (13.5.0)
* [Breaking Change] Rename the preview WithStreaming method to WithAgentCoreStreaming

## Release 2026-07-07

### Aspire.Hosting.AWS (13.4.0)
* [Preview] Add support for deploying to Bedrock AgentCore
* When deploying to AgentCore support provisioning AgentCore memory
* [Breaking Change] Rename the preview WithInMemory method to WithAgentCoreMemory

## Release 2026-06-19

### Aspire.Hosting.AWS (13.3.1)
* Apply [Experimental(ASPIREAWSAGENTCORE001)] to AgentCore extension methods individually so warnings fire at consumer call sites.
* Inject AWS_ENDPOINT_URL_BEDROCK_AGENTCORE via a BeforeStartEvent hook instead of a custom WithReference overload, so consumers use Aspire's stock WithReference without overload-resolution conflicts.

## Release 2026-06-15

### Aspire.Hosting.AWS (13.3.0)
* Added experimental support for AWS.AgentCore.Hosting and AWS.AgentCore.Testing packages. Features include: AddAgentCoreRuntime for registering agents with embedded runtime and chat emulators, WithStreaming for SSE streaming mode, WithInMemory for short-term memory emulation, and WithReference for injecting the runtime emulator endpoint via the AWS SDK service endpoint override pattern. All APIs are behind the ASPIREAWSAGENTCORE001 experimental flag.

## Release 2026-05-14

### Aspire.Hosting.AWS (13.2.0)
* Apply Aspire parameters to CloudFormation template parameters as part of deployment
* Fix issue with CloudFormation template include Aspire value expressions
* Add support for S3 assets when provisioning AWS app resources

## Release 2026-05-12

### Aspire.Hosting.AWS (13.1.0)
* Resolve WithEnvironment callbacks during publish for all compute targets (ECS Fargate, ECS Fargate Express, ECS Fargate with ALB, Lambda)
* Support ParameterResource in WithEnvironment by mapping to CloudFormation parameters at deploy time
* Update the AWS dependencies
* Add support emulating Lambda DynamoDB Stream event source using the WithDynamoDBStreamsEventSource extension method
* Update to Aspire 13.3
* Add support for deleting the CloudFormation stack as part of the 'aspire destroy' command

## Release 2026-05-05 #3

### Aspire.Hosting.AWS (13.0.2)
* Fix Lambda class library WrapperProject failing to start on first `aspire run` due to missing runtimeconfig.json

## Release 2026-04-29

### Aspire.Hosting.AWS (13.0.1)
* Fix duplicate resource name when adding more than one SQS Event Source to a resource

## Release 2026-02-25

### Aspire.Hosting.AWS (13.0.0)
* Remove preview flags on Lambda integration APIs
* Updated to Aspire 13.0.0 packages
* [Experimental] Add initial publish/deploy support using the `AddAWSCDKEnvironment` extension method on `IDistributedApplicationBuilder`

## Release 2026-02-23

### Aspire.Hosting.AWS (9.4.1)
* Add checks for dev cert when choosing to enable Lambda HTTPS ports by default

## Release 2026-02-19

### Aspire.Hosting.AWS (9.4.0)
* Add HTTPS support for Lambda and API Gateway emulators
* [Breaking Change] Rename `Port` property to HttpPort to match new `HttpsPort` property on APIGatewayEmulatorOptions and LambdaEmulatorOptions
* Added new `DisableHttpsEndpoint` property to disable default allocation of HTTPS endpoints on APIGatewayEmulatorOptions and LambdaEmulatorOptions
* Change generation of Lambda launch settings profile to evaluate OutputPath property for launch profile working directory

## Release 2026-02-05

### Aspire.Hosting.AWS (9.3.2)
* Update to version 0.12.0 of Lambda Test Tool
* Update to version 1.14.2 of Amazon.Lambda.RuntimeSupport
* Update code setting up launch profile for Lambda functions to handle Lambda Test Tool's version of Amazon.Lambda.RuntimeSupport being renamed to Amazon.Lambda.RuntimeSupport.TestTool

## Release 2026-01-22

### Aspire.Hosting.AWS (9.3.1)
* Update AWSSDK.Core to 4.0.3.3

## Release 2025-10-24

### Aspire.Hosting.AWS (9.3.0)
* Update dependency versions
* [Breaking Change] Changed return type for AddAWSDynamoDBLocal to return IResourceBuilder<DynamoDBLocalResource> from IResourceBuilder<IDynamoDBLocalResource>. This allows access to the inherited APIs from DynamoDBLocalResource's parent ContainerResource type.

## Release 2025-07-02

### Aspire.Hosting.AWS (9.2.6)
* Fixed NullReferenceException thrown when provisioning a Cloud Foundation Tempalte without outputs

## Release 2025-06-27

### Aspire.Hosting.AWS (9.2.5)
* Integrate Lambda Test Tool's feature for allowing saving requests
* Fixed NullReferenceException thrown when provisioning a Cloud Foundation template without any outputs

## Release 2025-06-20

### Aspire.Hosting.AWS (9.2.4)
* Fix concurrency issue when reading output from external processes

## Release 2025-06-10

### Aspire.Hosting.AWS (9.2.3)
* Fixed issue with determining the framework or assembly for Lambda functions causing Lambda functions to fail to start
* Add the option for users to customize cloudformation stack tags

## Release 2025-05-19

### Aspire.Hosting.AWS (9.2.2)
* Update default Amazon.Lambda.TestTool version to 0.10.3
* Add IResourceWithWaitSupport support for CloudFormation provisioning. This is useful when using LocalStack container as the CloudFormation endpoint.

## Release 2025-05-08

### Aspire.Hosting.AWS (9.2.1)
* Add ability to set host port for DynamoDB Local
* Add ability to call WithImagePullPolicy for DynamoDB Local resource
* Add Display Names for API Gateway Emulator and Lambda Service Emulator endpoints
* Add Display Names for AWS CloudFormation Console stack links

## Release 2025-05-06

### Aspire.Hosting.AWS (9.2.0)
* Update to V4 of the AWS SDK for .NET
* Update to Aspire 9.2

## Release 2025-04-23

### Aspire.Hosting.AWS (9.1.9)
* Add option to disable sdk validation

## Release 2025-04-11

### Aspire.Hosting.AWS (9.1.8)
* Fixed issue with duplicate CDK output parameter names being used
* Update Amazon.Lambda.TestTool to version 0.10.1
* Update Amazon.Lambda.RuntimeSupport to version 1.13.0

## Release 2025-04-10

### Aspire.Hosting.AWS (9.1.7)
* Fixed issue with duplicate CDK output parameters attempting to be added

## Release 2025-04-07

### Aspire.Hosting.AWS (9.1.6)
* Add support for configuring a port for API Gateway and Lambda emulators
* Add support for configuring SQS event source for a Lambda function
* Update version of Amazon.Lambda.TestTool to install to version 0.10.0

## Release 2025-03-07

### Aspire.Hosting.AWS (9.1.5)
* Add a parent relationship between lambda emulator and functions
* Use the correct environment variable syntax to fix an issue on Rider macOS

## Release 2025-02-27

### Aspire.Hosting.AWS (9.1.4)
* Version bump Amazon.Lambda.TestTool to 0.9.0
* Update Aspire to 9.1.0 and switched to using LaunchProfileAnnotation instead of reflection

## Release 2025-02-20

### Aspire.Hosting.AWS (9.1.3)
* Add validation of AWS credentials
* Add support for adding Class Library Lambda Functions
* Add ability to configure log format and level for Lambda functions
* Version bump Amazon.Lambda.TestTool to 0.0.3

## Release 2025-02-07

### Aspire.Hosting.AWS (9.1.2)
* Add OpenTelemetry support for Lambda in the Aspire Dashboard
* Automatically install .NET Tool Amazon.Lambda.TestTool when running Lambda functions

## Release 2025-01-31 #2

### Aspire.Hosting.AWS (9.1.1)
* Fix namespace for AddAWSDynamoDBLocal extension method

## Release 2025-01-31

### Aspire.Hosting.AWS (9.1.0)
* First preview of Lambda local development preview. Subscribe to the following GitHub issues for preview progress and information on how to get started: https://github.com/aws/integrations-on-dotnet-aspire-for-aws/issues/17
* Update the project urls for the NuGet package
* Add Amazon DynamoDB Local support
* Fix issue with CloudFormationStack resource not using the override stackname property
* Use Aspire 9's WaitFor mechanism for waiting CloudFormation resource to be running
