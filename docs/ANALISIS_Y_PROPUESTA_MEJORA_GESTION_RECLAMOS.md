# ANÁLISIS Y PROPUESTA DE MEJORA DEL PROCESO DE GESTIÓN DE RECLAMOS

## 1. Objetivo del documento
Establecer un diagnóstico técnico-funcional del proceso actual de gestión de reclamos por exceso de consumo y definir una propuesta de mejora integral basada en automatización, estandarización de reglas de negocio y trazabilidad operativa.

## 2. Alcance
Este análisis cubre:
- Registro y clasificación de reclamos.
- Evaluación técnica de exceso de consumo (12 periodos históricos, validación de incremento > 40%, lecturas en cero, condiciones del medidor).
- Generación de resolución.
- Seguimiento operativo y control de desempeño.

No cubre en esta etapa:
- Integraciones en línea con sistemas externos distintos a NGC.
- Motor predictivo de fraude/consumo no supervisado.

## 3. Proceso actual (AS-IS)

### 3.1 Registro del reclamo
El cliente presenta el reclamo de forma presencial o telefónica. El operador registra en NGC:
- Motivo del reclamo.
- Periodo reclamado.
- Conceptos involucrados (ej.: exceso de consumo).
- Orden de trabajo, cuando aplica.

### 3.2 Descarga y preparación de información
El responsable descarga un Excel desde NGC y realiza tareas manuales:
- Limpieza de datos.
- Eliminación de columnas no relevantes.
- Adición de columna de análisis.
- Clasificación preliminar.

### 3.3 Clasificación operativa
Clasificación manual en:
- Fundado.
- Infundado.
- Improcedente.
- Inadmisible.
- No cumple criterios.
- Excede 40%.

### 3.4 Análisis técnico de exceso de consumo
El resolutor ejecuta validaciones manuales:
1. Descarga histórico (12 periodos).
2. Verifica lecturas en cero.
3. Revisa tipo de medidor (interior/fachada/poste).
4. Identifica cambios de medidor.
5. Calcula incremento porcentual y promedios.
6. Determina si existe error de lectura/facturación/acumulación.
7. Define refacturación.
8. Genera resolución en Word.

## 4. Hallazgos y problemas críticos
- Alta dependencia de Excel como herramienta transaccional.
- Proceso manual repetitivo con tiempos altos de resolución.
- Riesgo de error humano en clasificación y cálculos.
- Criterios aplicados de forma no uniforme entre resolutores.
- Baja trazabilidad de decisiones técnicas.
- Duplicidad de trabajo por reprocesos.
- Ausencia de alertas y métricas en tiempo real.

## 5. Tipología de reclamos identificada

### 5.1 Fundados
Aplica cuando existe evidencia técnica verificable:
- Error de lectura.
- Lectura cero indebida.
- Error de facturación.
- Acumulación incorrecta.
- Condición técnica validada de incremento > 40% con sustento.

### 5.2 Infundados
- Lectura correcta.
- Consumo real.
- No supera el 40%.
- Sin evidencia de error técnico.

### 5.3 No cumple criterios
- Menos de 12 periodos históricos.
- No cumple condiciones normativas mínimas.
- Datos insuficientes o inconsistentes para evaluación automática.

### 5.4 Improcedentes / Inadmisibles
- Materia no reclamable (ej. alumbrado público apagado).
- Caso fuera del marco normativo.
- Caso que corresponde a denuncia y no reclamo.

## 6. Propuesta de mejora (TO-BE)
Implementar un **Sistema de Gestión Automatizado de Reclamos** con:
- Integración con base de datos de origen (NGC o intercambio estructurado).
- Motor de reglas técnicas parametrizable.
- Clasificación automática del reclamo.
- Cálculo automático de promedio, variación y refacturación.
- Generación automática de resolución en PDF.
- Interfaz web operativa para carga, evaluación y consulta.
- Panel de seguimiento con indicadores de gestión.

## 7. Reglas de negocio propuestas (catálogo inicial)
1. **Regla de historial mínimo**: para evaluar exceso de consumo se requieren 12 periodos válidos previos.
2. **Regla de incremento porcentual**: calcular
   \[
   \text{Variación}(\%) = \frac{\text{ConsumoReclamado} - \text{Promedio12}}{\text{Promedio12}} \times 100
   \]
3. **Regla umbral 40%**: si variación > 40%, marcar como candidato fundado técnico.
4. **Regla de lecturas inválidas**: si existen lecturas en cero o inconsistentes, clasificar como “No cumple criterios” o “Requiere contraste” según política.
5. **Regla de consistencia de medidor**: cuando haya cambio de medidor o condición especial, exigir validación adicional.
6. **Regla de decisión final**:
   - Fundado: evidencia técnica de error y/o causal validada.
   - Infundado: consumo real sin causal técnica.
   - No cumple criterios: información insuficiente o no válida.
   - Improcedente/Inadmisible: fuera de marco normativo.

## 8. Arquitectura funcional recomendada
- **Capa Presentación**: interfaz web operativa para analistas y resolutores.
- **Capa API**: endpoints de registro, carga, evaluación, consulta y resolución.
- **Capa Servicios**: orquestación de negocio y persistencia.
- **Motor de Reglas**: módulo dedicado, auditable y versionable.
- **Capa Datos**: SQL Server con entidades normalizadas y trazabilidad.

## 9. Estructura de base de datos propuesta

### Tabla: `RECLAMOS`
- `id_reclamo` (PK)
- `fecha_reclamo`
- `suministro`
- `periodo_reclamado`
- `tipo_reclamo`
- `estado`
- `clasificacion`
- `resolutor`
- `resultado`
- `monto_refacturado`

### Tabla: `HISTORICO_CONSUMO`
- `id_historico` (PK)
- `suministro`
- `periodo`
- `lectura`
- `consumo`
- `tipo_lectura`
- `medidor_tipo`
- `cambio_medidor`

### Tabla: `EVALUACION_RECLAMO`
- `id_evaluacion` (PK)
- `id_reclamo` (FK)
- `incremento_porcentaje`
- `supera_40`
- `lectura_cero_detectada`
- `error_detectado`
- `requiere_contraste`
- `promedio_calculado`
- `fecha_evaluacion`
- `regla_version`

### Tabla: `ORDENES_TRABAJO`
- `id_orden` (PK)
- `id_reclamo` (FK)
- `fecha_visita`
- `lectura_tomada`
- `acta_generada`
- `estado_orden`

## 10. Indicadores de gestión (KPIs)
- Tiempo promedio de resolución (TAT).
- % de reclamos clasificados automáticamente.
- % de reclamos con intervención manual.
- Tasa de reproceso por inconsistencia de datos.
- % de reclamos fundados vs infundados.
- Productividad por resolutor (casos resueltos/periodo).

## 11. Plan de implementación propuesto

### Fase 1 — Estandarización (rápida)
- Consolidar reglas mínimas automáticas.
- Validar calidad de datos de entrada.
- Definir diccionario de estados y clasificaciones.

### Fase 2 — Automatización operativa
- Carga estructurada de históricos (Excel/API).
- Evaluación automática y clasificación inicial.
- Generación de resolución en PDF.

### Fase 3 — Control y trazabilidad
- Auditoría de decisiones por regla aplicada.
- Tablero de KPIs y alertas operativas.
- Gestión de backlog de casos excepcionales.

### Fase 4 — Optimización continua
- Parametrización avanzada de reglas.
- Integración más profunda con NGC.
- Analítica para prevención y priorización.

## 12. Riesgos y mitigaciones
- **Calidad de datos insuficiente** → validaciones y catálogos obligatorios.
- **Resistencia al cambio** → capacitación y despliegue por fases.
- **Diferencias de criterio** → reglas versionadas y comité de validación.
- **Dependencia de sistemas externos** → estrategia de contingencia por lotes.

## 13. Criterios de éxito
- Reducción medible del tiempo de resolución.
- Disminución de errores por reproceso.
- Homogeneidad en criterios de clasificación.
- Trazabilidad completa desde registro hasta resolución.
- Mayor satisfacción del cliente por tiempos y consistencia.

## 14. Conclusión ejecutiva
El proceso actual es técnicamente automatizable en alto porcentaje debido a que sus decisiones se basan en reglas objetivas (12 periodos, umbral del 40%, validación de lecturas, condiciones del medidor). Implementar un sistema automatizado con motor de reglas y trazabilidad permitirá mejorar eficiencia, consistencia y control operativo, elevando la calidad del servicio y la satisfacción del cliente final.

---

## Anexo A: Alineación con la implementación actual del proyecto
En esta solución ya se cuenta con:
- API .NET 8 con arquitectura por capas.
- SQL Server + Entity Framework Core.
- Motor de reglas inicial para promedio 12 periodos, variación > 40% y lecturas en cero.
- Carga masiva de históricos por Excel.
- Evaluación automática y clasificación.
- Generación de resolución en PDF.
- Interfaz web operativa para flujo end-to-end.

Siguiente mejora recomendada inmediata:
- Incorporar campos técnicos adicionales (`medidor_tipo`, `cambio_medidor`, `tipo_lectura`, `requiere_contraste`, `monto_refacturado`) para cubrir el 100% del marco funcional descrito en este documento.
