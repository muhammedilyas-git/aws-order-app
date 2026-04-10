data "archive_file" "lambda_zip" {
  type        = "zip"
  source_dir  = "${path.module}/../src/ApiBackend/publish"
  output_path = "${path.module}/ApiBackend.zip"
}

resource "aws_lambda_function" "api_handler" {
  filename         = data.archive_file.lambda_zip.output_path
  function_name    = "ApiBackendHandler"
  role             = aws_iam_role.lambda_role.arn
  handler          = "ApiBackend::ApiBackend.Function::FunctionHandler"
  runtime          = "dotnet8"
  source_code_hash = data.archive_file.lambda_zip.output_base64sha256
  timeout          = 30

  vpc_config {
    subnet_ids         = aws_subnet.private[*].id
    security_group_ids = [aws_security_group.lambda_sg.id]
  }

  environment {
    variables = {
      DB_CONNECTION_STRING = "Server=${aws_db_instance.app_db.address},${aws_db_instance.app_db.port};Database=master;User Id=adminuser;Password=SuperSecretPassword123!;TrustServerCertificate=True"
      S3_BUCKET_NAME       = aws_s3_bucket.app_bucket.id
      SNS_TOPIC_ARN        = aws_sns_topic.app_events.arn
    }
  }
}

data "aws_ami" "amazon_linux" {
  most_recent = true
  owners      = ["amazon"]

  filter {
    name   = "name"
    values = ["al2023-ami-2023.*-x86_64"]
  }
}

resource "aws_instance" "worker" {
  ami                  = data.aws_ami.amazon_linux.id
  instance_type        = "t3.micro"
  subnet_id            = aws_subnet.public[0].id
  iam_instance_profile = aws_iam_instance_profile.ec2_profile.name
  vpc_security_group_ids = [aws_security_group.ec2_sg.id]

  tags = {
    Name = "WorkerInstance"
  }
}
