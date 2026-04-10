# S3 Bucket
resource "aws_s3_bucket" "app_bucket" {
  bucket_prefix = "serverless-app-bucket-"
  force_destroy = true
}

resource "aws_s3_bucket_public_access_block" "app_bucket" {
  bucket = aws_s3_bucket.app_bucket.id

  block_public_acls       = true
  block_public_policy     = true
  ignore_public_acls      = true
  restrict_public_buckets = true
}

# RDS
resource "aws_db_subnet_group" "rds_subnet_group" {
  name       = "rds-subnet-group"
  subnet_ids = aws_subnet.private[*].id
}

resource "aws_db_instance" "app_db" {
  identifier           = "app-db"
  allocated_storage   = 20
  engine              = "sqlserver-ex"
  engine_version      = "15.00.4043.16.v1"
  instance_class      = "db.t3.micro"
  username            = "adminuser"
  password            = "SuperSecretPassword123!" # In real use, use SecretsManager
  db_subnet_group_name = aws_db_subnet_group.rds_subnet_group.name
  vpc_security_group_ids = [aws_security_group.rds_sg.id]
  skip_final_snapshot = true
  publicly_accessible = false
}
