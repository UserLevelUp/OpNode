# Check compatibility for stored statistics

pWordLib's Average calculates a mean but saves the sum. Min and Max start at zero, so an all-positive minimum or all-negative maximum can become zero. OpNode 2 computes the mathematical result on recalculation and leaves stored values alone on open.

Before relying on recalculation for historical workbooks, compare a representative copy containing these operations with its saved values. Decide whether old statistics require an opt-in compatibility mode. The synthetic tests can verify both formulas but cannot tell which result an existing workbook's owner expects.
