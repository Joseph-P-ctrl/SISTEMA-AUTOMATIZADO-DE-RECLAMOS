# INFORME EJECUTIVO
## Automatización del Proceso de Gestión de Reclamos por Exceso de Consumo

**Proyecto:** SistemaReclamos  
**Fecha:** 03/03/2026  
**Versión:** 1.0

---

## 1. Resumen ejecutivo
El proceso actual de gestión de reclamos presenta alta carga manual, dependencia de Excel y criterios de evaluación no homogéneos. Esto incrementa el tiempo de resolución, el riesgo de error y la variabilidad en decisiones.

Se propone e implementa una solución automatizada basada en .NET 8, SQL Server y motor de reglas técnicas. La solución permite evaluar reclamos con criterios estandarizados, clasificar automáticamente casos por exceso de consumo y generar resoluciones en PDF con trazabilidad.

## 2. Situación actual (AS-IS)
- Registro de reclamos en NGC con intervención operativa manual.
- Descarga de archivos Excel para limpieza y clasificación previa.
- Análisis técnico manual por resolutor (12 periodos, 40%, lecturas, validaciones técnicas).
- Emisión de resolución mediante documentos Word por combinación.

## 3. Problemas de negocio identificados
- Alto tiempo de atención por tareas repetitivas.
- Riesgo de errores en cálculo y clasificación.
- Criterios distintos según operador/resolutor.
- Baja trazabilidad de decisiones técnicas.
- Duplicidad de trabajo entre áreas.

## 4. Solución propuesta (TO-BE)
Implementar un sistema integral con:
- Ingesta de históricos (Excel / integración).
- Motor de reglas de negocio parametrizable.
- Clasificación automática de reclamos.
- Cálculo automático de indicadores técnicos y refacturación.
- Emisión automática de resolución en PDF.
- Panel web operativo para usuarios internos.

## 5. Reglas técnicas clave
- Validación de al menos 12 periodos históricos válidos.
- Cálculo de promedio de consumo de 12 periodos.
- Cálculo de incremento porcentual del periodo reclamado.
- Detección de variación superior al 40%.
- Detección de lecturas en cero o inconsistentes.
- Clasificación automática en Fundado / Infundado / No cumple criterios.

## 6. Modelo de datos objetivo
- RECLAMOS
- HISTORICO_CONSUMO
- EVALUACION_RECLAMO
- ORDENES_TRABAJO

Con trazabilidad de fecha, reglas aplicadas, resultado de evaluación y estado operativo del caso.

## 7. Beneficios esperados
- Reducción del tiempo de resolución por caso.
- Disminución de errores operativos.
- Estandarización de decisiones técnicas.
- Mejora de trazabilidad y auditoría.
- Mayor productividad del equipo resolutor.
- Mejor experiencia del cliente final.

## 8. Estado de implementación actual
Se cuenta con un MVP operativo que incluye:
- API .NET 8 con arquitectura por capas.
- Persistencia en SQL Server (LocalDB para entorno local).
- Motor de reglas para 12 periodos, 40% y lecturas en cero.
- Carga masiva de histórico desde Excel.
- Clasificación automática del reclamo.
- Generación automática de resolución PDF.
- Interfaz web funcional para flujo completo.

## 9. Roadmap recomendado
### Fase 1 (corto plazo)
- Integración controlada con NGC.
- Fortalecimiento de calidad de datos.
- Catálogos y políticas de clasificación.

### Fase 2 (mediano plazo)
- Parametrización avanzada de reglas.
- Cálculo automático de refacturación.
- Gestión de excepciones y contraste técnico.

### Fase 3 (continuidad)
- Dashboard gerencial de KPIs.
- Alertas preventivas.
- Analítica de tendencias y priorización.

## 10. Indicadores de éxito
- Tiempo promedio de resolución (TAT).
- % de reclamos clasificados automáticamente.
- % de casos con reproceso.
- Precisión de clasificación vs revisión experta.
- Satisfacción del cliente y cumplimiento regulatorio.

## 11. Conclusión
La automatización del proceso es técnica y operativamente viable. Dado que las decisiones clave se sustentan en reglas objetivas, la implementación propuesta incrementa eficiencia, consistencia y control. El estado actual del proyecto permite avanzar a una etapa de adopción operativa con mejoras progresivas orientadas a escalabilidad y gobierno de datos.
