import React, { useMemo, useState } from 'react';
import { Pressable, ScrollView, StyleSheet, Text, useWindowDimensions, View } from 'react-native';
import Svg, { Circle, Line, Path, Rect } from 'react-native-svg';

const chartSeries = [
  { key: 'ctl', label: 'CTL', color: '#34d399' },
  { key: 'atl', label: 'ATL', color: '#f59e0b' },
  { key: 'tsb', label: 'TSB', color: '#60a5fa' },
];

export function MetricChart({ title, subtitle, points, futureStartIndex = null }) {
  const { width } = useWindowDimensions();
  const [selectedIndex, setSelectedIndex] = useState(points.length - 1);
  const isNarrow = width < 480;

  const geometry = useMemo(() => {
    const paddingLeft = 18;
    const paddingRight = 18;
    const paddingTop = 16;
    const paddingBottom = 28;
    const baseWidth = Math.max(width - (isNarrow ? 56 : 84), 280);
    const chartWidth = Math.max(baseWidth, points.length * 52);
    const chartHeight = 220;
    const values = points.flatMap((point) => chartSeries.map((series) => point[series.key]));
    const minValue = Math.min(...values);
    const maxValue = Math.max(...values);
    const spread = Math.max(maxValue - minValue, 12);
    const yMin = minValue - spread * 0.12;
    const yMax = maxValue + spread * 0.12;
    const plotWidth = chartWidth - paddingLeft - paddingRight;
    const plotHeight = chartHeight - paddingTop - paddingBottom;

    const xForIndex = (index) => (
      points.length === 1
        ? paddingLeft + plotWidth / 2
        : paddingLeft + (index / (points.length - 1)) * plotWidth
    );
    const yForValue = (value) => paddingTop + ((yMax - value) / (yMax - yMin)) * plotHeight;

    return {
      chartHeight,
      chartWidth,
      paddingBottom,
      paddingLeft,
      paddingRight,
      plotHeight,
      plotWidth,
      xForIndex,
      yForValue,
      yMax,
      yMin,
    };
  }, [isNarrow, points, width]);

  const selected = points[selectedIndex] ?? points[points.length - 1];
  const selectedHistorical = futureStartIndex === null || selectedIndex < futureStartIndex;

  return (
    <View style={styles.container}>
      <View style={styles.header}>
        <View>
          <Text style={styles.title}>{title}</Text>
          {subtitle ? <Text style={styles.subtitle}>{subtitle}</Text> : null}
        </View>
        <Text style={styles.selectionLabel}>{selected.label}</Text>
      </View>

      <ScrollView horizontal showsHorizontalScrollIndicator={false}>
        <Svg width={geometry.chartWidth} height={geometry.chartHeight}>
          {[0.25, 0.5, 0.75].map((ratio) => {
            const y = 16 + geometry.plotHeight * ratio;
            return (
              <Line
                key={ratio}
                x1={geometry.paddingLeft}
                x2={geometry.chartWidth - geometry.paddingRight}
                y1={y}
                y2={y}
                stroke="#1f2937"
                strokeDasharray="4 6"
                strokeWidth="1"
              />
            );
          })}

          {chartSeries.map((series) => (
            <React.Fragment key={series.key}>
              <Path
                d={buildPath(points, series.key, geometry, 0, futureStartIndex ?? points.length)}
                stroke={series.color}
                strokeWidth="3"
                fill="none"
              />
              {futureStartIndex !== null && futureStartIndex < points.length ? (
                <Path
                  d={buildPath(points, series.key, geometry, Math.max(futureStartIndex - 1, 0), points.length)}
                  stroke={series.color}
                  strokeOpacity="0.35"
                  strokeWidth="3"
                  fill="none"
                />
              ) : null}
            </React.Fragment>
          ))}

          {points.map((point, index) => {
            const x = geometry.xForIndex(index);
            const isFuture = futureStartIndex !== null && index >= futureStartIndex;

            return (
              <React.Fragment key={point.label}>
                <Rect
                  x={x - 18}
                  y={0}
                  width={36}
                  height={geometry.chartHeight}
                  fill="transparent"
                  onPress={() => setSelectedIndex(index)}
                />
                {chartSeries.map((series) => (
                  <Circle
                    key={`${point.label}-${series.key}`}
                    cx={x}
                    cy={geometry.yForValue(point[series.key])}
                    r={selectedIndex === index ? 5 : 3}
                    fill={series.color}
                    fillOpacity={isFuture ? 0.5 : 1}
                  />
                ))}
              </React.Fragment>
            );
          })}
        </Svg>
      </ScrollView>

      <View style={styles.labels}>
        {points.map((point, index) => (
          <Pressable key={point.label} onPress={() => setSelectedIndex(index)} style={styles.labelChip}>
            <Text style={[styles.labelText, selectedIndex === index && styles.labelTextActive]}>{point.label}</Text>
          </Pressable>
        ))}
      </View>

      <View style={styles.legend}>
        {chartSeries.map((series) => (
          <View key={series.key} style={styles.legendItem}>
            <View style={[styles.legendDot, { backgroundColor: series.color }]} />
            <Text style={styles.legendText}>
              {series.label} {selected[series.key]}
            </Text>
          </View>
        ))}
      </View>

      {futureStartIndex !== null ? (
        <Text style={styles.futureNote}>
          {selectedHistorical ? 'Historical model state' : 'Projected planning state'}
        </Text>
      ) : null}
    </View>
  );
}

function buildPath(points, key, geometry, startIndex, endIndex) {
  const segment = points.slice(startIndex, endIndex);
  if (segment.length === 0) {
    return '';
  }

  return segment
    .map((point, localIndex) => {
      const index = startIndex + localIndex;
      const x = geometry.xForIndex(index);
      const y = geometry.yForValue(point[key]);
      return `${localIndex === 0 ? 'M' : 'L'} ${x} ${y}`;
    })
    .join(' ');
}

const styles = StyleSheet.create({
  container: {
    gap: 14,
  },
  header: {
    flexDirection: 'row',
    justifyContent: 'space-between',
    gap: 12,
    alignItems: 'flex-start',
  },
  title: {
    color: '#ffffff',
    fontSize: 16,
    fontWeight: '700',
  },
  subtitle: {
    color: '#9ca3af',
    fontSize: 12,
    marginTop: 4,
  },
  selectionLabel: {
    color: '#d1d5db',
    fontSize: 12,
    fontWeight: '700',
    backgroundColor: '#0f172a',
    paddingHorizontal: 10,
    paddingVertical: 8,
    borderRadius: 999,
  },
  labels: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    gap: 8,
  },
  labelChip: {
    paddingHorizontal: 10,
    paddingVertical: 6,
    borderRadius: 999,
    backgroundColor: '#0f172a',
  },
  labelText: {
    color: '#6b7280',
    fontSize: 11,
    fontWeight: '700',
  },
  labelTextActive: {
    color: '#ffffff',
  },
  legend: {
    flexDirection: 'row',
    flexWrap: 'wrap',
    gap: 12,
  },
  legendItem: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 8,
  },
  legendDot: {
    width: 10,
    height: 10,
    borderRadius: 999,
  },
  legendText: {
    color: '#d1d5db',
    fontSize: 12,
    fontWeight: '600',
  },
  futureNote: {
    color: '#9ca3af',
    fontSize: 12,
  },
});
