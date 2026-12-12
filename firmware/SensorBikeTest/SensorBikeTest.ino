#include <Arduino.h>

// Teste de bancada: contato magnetico passivo entre GPIO27 e GND.
// Nunca conectar o sensor a 5V ou manter ligado ao mostrador original.
constexpr uint8_t SENSOR_PIN = 27;
constexpr uint32_t DEBOUNCE_MS = 10;
constexpr uint32_t STATUS_INTERVAL_MS = 1000;

int lastRawState = HIGH;
int stableState = HIGH;
uint32_t lastRawChangeMs = 0;
uint32_t lastStatusMs = 0;
uint32_t passageCount = 0;
uint32_t lastPassageMs = 0;
bool hasPreviousPassage = false;

void printStatus() {
  Serial.print("CONTATO=");
  Serial.print(stableState == LOW ? "FECHADO" : "ABERTO");
  Serial.print(" PASSAGENS=");
  Serial.println(passageCount);
}

void setup() {
  pinMode(SENSOR_PIN, INPUT_PULLUP);
  Serial.begin(115200);
  lastRawState = digitalRead(SENSOR_PIN);
  stableState = lastRawState;
  lastRawChangeMs = millis();
  lastStatusMs = millis();
  Serial.println("TESTE SENSOR BIKE - GPIO27 / GND - 115200 baud");
  printStatus();
}

void loop() {
  const uint32_t now = millis();
  const int rawState = digitalRead(SENSOR_PIN);

  if (rawState != lastRawState) {
    lastRawState = rawState;
    lastRawChangeMs = now;
  }

  // Conta somente a transicao aberta -> fechada apos estabilizar.
  if (rawState != stableState && now - lastRawChangeMs >= DEBOUNCE_MS) {
    stableState = rawState;
    if (stableState == LOW) {
      ++passageCount;
      Serial.print("PASSAGEM ");
      Serial.print(passageCount);
      Serial.print(" TEMPO_MS=");
      Serial.print(now);
      Serial.print(" INTERVALO_MS=");
      if (hasPreviousPassage) {
        Serial.println(now - lastPassageMs);
      } else {
        Serial.println("NA");
      }
      lastPassageMs = now;
      hasPreviousPassage = true;
    }
    printStatus();
  }

  // Confirma que a placa esta comunicando, mesmo com a bike parada.
  if (now - lastStatusMs >= STATUS_INTERVAL_MS) {
    lastStatusMs = now;
    printStatus();
  }
}
