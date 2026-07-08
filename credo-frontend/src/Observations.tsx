import { useParams } from "react-router";
import useGetObservationsForPatient from "./hooks/useGetObservationsForPatient";
import { Stack, Typography, TableContainer, Table, TableHead, TableRow, TableCell, TableBody } from "@mui/material";

export default function Observations() {
  const { patientId } = useParams();
  const { data: observationList } = useGetObservationsForPatient(patientId);

  if (observationList?.length === 0) {
    return (
      <Stack>
        <Typography variant="h2">Observations</Typography>
        <Typography>This patient has no observations.</Typography>
      </Stack>
    );
  }

  return (
    <Stack>
      <Typography variant="h2">Observations</Typography>
      <TableContainer>
        <Table>
          <TableHead>
            <TableRow>
              <TableCell>Code</TableCell>
              <TableCell>Code Description</TableCell>
              <TableCell>Status</TableCell>
              <TableCell>Effective Date Time</TableCell>
            </TableRow>
          </TableHead>
          <TableBody>
            {observationList?.map((observation) => (
              <TableRow key={observation.id}>
                <TableCell>{observation.code}</TableCell>
                <TableCell>{observation.codeDescription}</TableCell>
                <TableCell>{observation.status}</TableCell>
                <TableCell>{observation.effectiveDateTime}</TableCell>
              </TableRow>
            ))}
          </TableBody>
        </Table>
      </TableContainer>
    </Stack>
  );
}
