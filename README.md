# AWS .NET Core Serverless Project Guide

This guide provides a step-by-step process used to build, secure, and deploy this .NET Core application on AWS via Terraform.

## Architecture Overview

1. **Networking**: A custom VPC with Public and Private subnets to secure resources.
2. **Security & IAM**: IAM roles and policies to enforce the Principle of Least Privilege.
3. **Database**: Amazon RDS (SQL Server) residing in the private subnet.
4. **Storage**: Amazon S3 for file uploads or static assets.
5. **Messaging**: Amazon SNS and SQS for decoupled, asynchronous communication.
6. **Compute**:
   - **AWS Lambda**: Serverless backend for handling HTTP requests.
   - **Amazon EC2**: For long-running background processes or workers.
7. **API Layer**: Amazon API Gateway to expose Lambda functions securely.
8. **Infrastructure as Code**: Terraform to manage all AWS resources.

## Step 1: Initial Setup

1. **Prerequisites**:
   - .NET 8 SDK
   - Terraform CLI
   - AWS CLI configured (`aws configure`)
2. **Project Structure**:
   ```bash
   mkdir AwsDotNetProject
   cd AwsDotNetProject
   mkdir terraform src
   ```

## Step 2: Initialize the .NET Core Applications

Navigate to the `src` folder.

1. **Lambda API Backend**:
   ```bash
   dotnet new install Amazon.Lambda.Templates
   dotnet new lambda.EmptyFunction -n ApiBackend
   ```
2. **Add NuGet Packages**:
   ```bash
   cd ApiBackend
   dotnet add package AWSSDK.S3
   dotnet add package AWSSDK.SQS
   dotnet add package AWSSDK.SimpleNotificationService
   dotnet add package Dapper
   dotnet add package Microsoft.Data.SqlClient
   ```

## Step 3: Terraform Foundations

In the `terraform` folder, configure `main.tf`:
```hcl
terraform {
  required_providers { aws = { source = "hashicorp/aws", version = "~> 5.0" } }
}
provider "aws" { region = "us-east-1" }
```
Run `terraform init`.

## Step 4: Networking (`network.tf`)
- Create a VPC (`aws_vpc`) with `10.0.0.0/16`.
- Create Public Subnets (for Internet) and Private Subnets (for Lambda & RDS).
- Setup Internet Gateway and NAT Gateway with appropriate Route Tables.

## Step 5: Security & IAM (`security.tf`)
- **Security Groups**: 
   - `lambda-sg`: Egress only.
   - `rds-sg`: Ingress restricted to 1433 via `lambda-sg`.
- **IAM Roles**: Lambda Execution Role granting S3, SNS, and VPC Access permissions dynamically.

## Step 6: Data Layer (`data.tf`)
- **S3**: Provision an `aws_s3_bucket` with Public Access Blocks enabled.
- **RDS**: Provision SQL Server Express (`aws_db_instance`) inside the Private Subnets using a Subnet Group. Hook up the RDS Security Group.

## Step 7: Compute Layer (`compute.tf`)
- Zip the Lambda output directory using `archive_file`.
- Provision the `aws_lambda_function` using `.NET 8` runtime.
- Define environment variables for the function passing the `S3_BUCKET_NAME`, `SNS_TOPIC_ARN`, and the SQL Server `DB_CONNECTION_STRING` ensuring it utilizes the `.address` property instead of `.endpoint` to enforce comma-separated formatting.
- Map the explicit `vpc_config` assigning private subnets and security group.

## Step 8: API Gateway (`api.tf`)
- Create `aws_api_gateway_rest_api`.
- Set up a proxy resource `{proxy+}` to catch all routes.
- Integrate it with Lambda via `AWS_PROXY`.
- Grant API Gateway permissions to invoke Lambda.

## Step 9: Application Logic (`src/ApiBackend/Function.cs`)
Implement the Lambda Handler to:
1. Initialize the SQL string and execute a test query via Dapper.
2. Read the request body and save it directly to the injected S3 Bucket.
3. Publish a success event to the injected SNS Topic.
4. Return an APIGatewayProxyResponse with a `200 OK`.

## Step 10: Build and Deploy

1. **Build and Package Lambda**:
   ```bash
   cd src/ApiBackend
   dotnet publish -c Release -o ./publish
   Compress-Archive -Path ./publish/* -DestinationPath ./ApiBackend.zip -Update
   ```
2. **Apply Infrastructure**:
   ```bash
   cd ../../terraform
   terraform init
   terraform apply
   ```

Deployments will generate an `api_url` output which can be used to test the full architectural flow.
