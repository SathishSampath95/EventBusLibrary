
# Local Kafka & Zookeeper Setup for CAP Project

This guide helps you quickly set up **Kafka** and **Zookeeper** locally using Docker, so you can run and test the CAP (DotNetCore.CAP) project with ease.

---

## Step 1: Run Zookeeper

Zookeeper is required for Kafka to function properly. Run the following command:

```
docker run -d --name zookeeper -p 2181:2181 zookeeper:3.8
```

```-d``` → runs container in detached mode

```-p 2181:2181``` → maps Zookeeper port to your host

## Step 2: Run Kafka
Kafka depends on Zookeeper, so make sure Zookeeper is running first.

### Option 1: Using localhost (works on most systems)
```
docker run -d --name kafka \
  -p 9092:9092 \
  -e KAFKA_BROKER_ID=1 \
  -e KAFKA_ZOOKEEPER_CONNECT=localhost:2181 \
  -e KAFKA_LISTENERS=PLAINTEXT://0.0.0.0:9092 \
  -e KAFKA_ADVERTISED_LISTENERS=PLAINTEXT://localhost:9092 \
  -e KAFKA_OFFSETS_TOPIC_REPLICATION_FACTOR=1 \
  wurstmeister/kafka
  ```
### Option 2: Using host.docker.internal / 127.0.0.1 (for Colima / Docker on Mac)

```docker run -d --name kafka \
  -p 9092:9092 \
  -e KAFKA_BROKER_ID=1 \
  -e KAFKA_ZOOKEEPER_CONNECT=host.docker.internal:2181 \
  -e KAFKA_LISTENERS=PLAINTEXT://0.0.0.0:9092 \
  -e KAFKA_ADVERTISED_LISTENERS=PLAINTEXT://127.0.0.1:9092 \
  -e KAFKA_OFFSETS_TOPIC_REPLICATION_FACTOR=1 \
  wurstmeister/kafka
  ``` 
#### Tip: Always use 127.0.0.1 in your CAP configuration to avoid IPv6 connection issues (::1 errors).

## Step 3: Verify Kafka is Running
Check if Kafka is reachable:

```telnet 127.0.0.1 9092```
- Should connect successfully.
- If successful, your CAP application can now publish and consume events locally.

## CAP Configuration Reminder
In your .NET project, configure EventBus to use Kafka:

```
builder.Services.AddEventBus(builder.Configuration, typeof(AppDbContext), null);
```

🎉 You’re all set! Your local Kafka + Zookeeper environment is ready for CAP development and testing.
