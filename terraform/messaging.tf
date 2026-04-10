resource "aws_sns_topic" "app_events" {
  name = "application-events-topic"
}

resource "aws_sqs_queue" "app_queue" {
  name = "application-events-queue"
}

resource "aws_sns_topic_subscription" "app_sqs_target" {
  topic_arn = aws_sns_topic.app_events.arn
  protocol  = "sqs"
  endpoint  = aws_sqs_queue.app_queue.arn
}

resource "aws_sqs_queue_policy" "app_queue_policy" {
  queue_url = aws_sqs_queue.app_queue.id

  policy = jsonencode({
    Version = "2012-10-17"
    Id      = "sqspolicy"
    Statement = [
      {
        Sid       = "First"
        Effect    = "Allow"
        Principal = "*"
        Action    = "sqs:SendMessage"
        Resource  = aws_sqs_queue.app_queue.arn
        Condition = {
          ArnEquals = {
            "aws:SourceArn" = aws_sns_topic.app_events.arn
          }
        }
      }
    ]
  })
}
