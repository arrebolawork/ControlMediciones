import { zodResolver } from '@hookform/resolvers/zod'
import { Alert, Button, Group, Loader, Modal, NumberInput, Paper, Select, Stack, Text, TextInput, Textarea, Title } from '@mantine/core'
import { useDebouncedValue } from '@mantine/hooks'
import { useQuery } from '@tanstack/react-query'
import { useMemo, useRef, useState } from 'react'
import { useForm, useWatch } from 'react-hook-form'
import { z } from 'zod'
import { normativaApi, type TipoHabitacionDto } from '../normativa/normativaApi'
import { TimedAlert } from '../notifications/TimedAlert'
import type {
  CrearObraConEstructuraInput,
  EscaleraEstructuraInput,
  ManoEstructuraInput,
  PlantaEstructuraInput,
  PortalEstructuraInput,
} from './types'
import { worksApi } from './worksApi'

const obraSchema = z.object({
  nombre: z.string().trim().min(1, 'El nombre es obligatorio.').max(160, 'Máximo 160 caracteres.'),
  cliente: z.string().max(160, 'Máximo 160 caracteres.'),
  direccion: z.string().max(300, 'Máximo 300 caracteres.'),
  fechaInicio: z.string(),
  fechaLimiteEntrega: z.string(),
  observaciones: z.string().max(2000, 'Máximo 2000 caracteres.'),
}).superRefine((values, context) => {
  if (values.fechaInicio && values.fechaLimiteEntrega && values.fechaLimiteEntrega < values.fechaInicio) {
    context.addIssue({
      code: 'custom',
      path: ['fechaLimiteEntrega'],
      message: 'La fecha límite no puede ser anterior a la fecha de inicio.',
    })
  }
})

type ObraFormValues = z.infer<typeof obraSchema>
type DraftRoom = { key: string; typeId: string; quantity: number }
type DraftHand = { key: string; name: string; rooms: DraftRoom[] }
type DraftFloor = { key: string; number: number; hands: DraftHand[] }
type DraftStair = { key: string; name: string; floors: DraftFloor[] }
type DraftPortal = { key: string; name: string; observations: string; stairs: DraftStair[] }

interface ObraEstructuraFormProps {
  opened: boolean
  saving: boolean
  onClose: () => void
  onSubmit: (input: CrearObraConEstructuraInput) => void
}

export function ObraEstructuraForm({ opened, saving, onClose, onSubmit }: ObraEstructuraFormProps) {
  const nextKey = useRef(0)
  const createKey = () => `element-${nextKey.current++}`
  const [portals, setPortals] = useState<DraftPortal[]>(() => [createInitialPortal()])
  const form = useForm<ObraFormValues>({ resolver: zodResolver(obraSchema), defaultValues: emptyValues })
  const values = useWatch<ObraFormValues>({ control: form.control, defaultValue: emptyValues }) as ObraFormValues
  const typesQuery = useQuery({
    queryKey: ['tipos-habitacion'],
    queryFn: normativaApi.listTiposHabitacion,
    enabled: opened,
  })
  const activeTypes = useMemo(() => typesQuery.data?.filter((type) => type.activo) ?? [], [typesQuery.data])
  const displayPortals = useMemo(() => applyDefaultType(portals, activeTypes[0]?.id ?? ''),
    [portals, activeTypes])

  const input = useMemo(() => buildInput(values, displayPortals), [values, displayPortals])
  const [debouncedInput] = useDebouncedValue(input, 350)
  const previewQuery = useQuery({
    queryKey: ['obra-estructura-preview', debouncedInput],
    queryFn: () => worksApi.previewStructure(debouncedInput!),
    enabled: opened && debouncedInput !== null && activeTypes.length > 0,
    retry: false,
  })

  const handleSubmit = form.handleSubmit((formValues) => {
    const currentInput = buildInput(formValues, displayPortals)
    if (currentInput) onSubmit(currentInput)
  })

  const updatePortal = (index: number, update: (portal: DraftPortal) => DraftPortal) =>
    setPortals((current) => current.map((portal, itemIndex) => itemIndex === index ? update(portal) : portal))

  return (
    <Modal opened={opened} onClose={onClose} title="Nueva obra y estructura residencial" centered size="xl"
      closeOnClickOutside={!saving} closeOnEscape={!saving}>
      <form onSubmit={handleSubmit} noValidate>
        <Stack gap="md">
          <Title order={4}>Datos de la obra</Title>
          <TextInput label="Nombre de la obra" required {...form.register('nombre')}
            error={form.formState.errors.nombre?.message} />
          <Group grow align="flex-start">
            <TextInput label="Cliente" {...form.register('cliente')}
              error={form.formState.errors.cliente?.message} />
            <TextInput label="Dirección" {...form.register('direccion')}
              error={form.formState.errors.direccion?.message} />
          </Group>
          <Group grow align="flex-start">
            <TextInput type="date" label="Fecha de inicio" {...form.register('fechaInicio')} />
            <TextInput type="date" label="Fecha límite de entrega" {...form.register('fechaLimiteEntrega')}
              error={form.formState.errors.fechaLimiteEntrega?.message} />
          </Group>
          <Textarea label="Observaciones" minRows={2} autosize {...form.register('observaciones')}
            error={form.formState.errors.observaciones?.message} />

          <Group justify="space-between" mt="sm">
            <Title order={4}>Estructura del edificio</Title>
            <Button type="button" variant="light" onClick={() => setPortals((current) => [
              ...current, createPortal(`Portal ${current.length + 1}`, createKey, activeTypes[0]?.id ?? ''),
            ])}>Añadir portal</Button>
          </Group>

          {typesQuery.isPending ? (
            <Group><Loader size="sm" /><Text c="dimmed">Cargando tipos de habitación…</Text></Group>
          ) : typesQuery.isError ? (
            <TimedAlert title="No se pudieron cargar los tipos de habitación">{getErrorMessage(typesQuery.error)}</TimedAlert>
          ) : activeTypes.length === 0 ? (
            <Alert color="yellow" title="No hay tipos de habitación activos">
              Activa al menos un tipo normativo antes de configurar viviendas.
            </Alert>
          ) : (
            displayPortals.map((portal, portalIndex) => (
              <Paper key={portal.key} p="md" radius="md" withBorder>
                <Stack gap="sm">
                  <Group justify="space-between">
                    <Title order={5}>Portal {portalIndex + 1}</Title>
                    <Button type="button" size="xs" color="red" variant="subtle"
                      onClick={() => setPortals((current) => current.filter((_, index) => index !== portalIndex))}>
                      Quitar portal
                    </Button>
                  </Group>
                  <TextInput label="Nombre del portal" value={portal.name}
                    onChange={(event) => updatePortal(portalIndex, (value) => ({ ...value, name: event.currentTarget.value }))} />
                  <Textarea label="Observaciones del portal" value={portal.observations} minRows={1} autosize
                    onChange={(event) => updatePortal(portalIndex, (value) => ({ ...value, observations: event.currentTarget.value }))} />
                  <Group justify="space-between">
                    <Text fw={600}>Escaleras</Text>
                    <Button type="button" size="xs" variant="light" onClick={() => updatePortal(portalIndex, (value) => ({
                      ...value, stairs: [...value.stairs,
                        createStair(`Escalera ${value.stairs.length + 1}`, createKey, activeTypes[0]?.id ?? '')],
                    }))}>Añadir escalera</Button>
                  </Group>
                  {portal.stairs.map((stair, stairIndex) => (
                    <Paper key={stair.key} p="sm" radius="sm" withBorder>
                      <Stack gap="sm">
                        <Group justify="space-between">
                          <Text fw={600}>Escalera {stairIndex + 1}</Text>
                          <Button type="button" size="xs" color="red" variant="subtle"
                            onClick={() => updatePortal(portalIndex, (value) => ({
                              ...value, stairs: value.stairs.filter((_, index) => index !== stairIndex),
                            }))}>Quitar escalera</Button>
                        </Group>
                        <TextInput label="Nombre de la escalera" value={stair.name}
                          onChange={(event) => updatePortal(portalIndex, (value) => updateStair(value, stairIndex,
                            (item) => ({ ...item, name: event.currentTarget.value })))} />
                        <Group justify="space-between">
                          <Text fw={600}>Plantas</Text>
                          <Button type="button" size="xs" variant="light" onClick={() => updatePortal(portalIndex, (value) =>
                            updateStair(value, stairIndex, (item) => ({
                              ...item, floors: [...item.floors, createFloor(item.floors.length, createKey, activeTypes[0]?.id ?? '')],
                            })))}>Añadir planta</Button>
                        </Group>
                        {stair.floors.map((floor, floorIndex) => (
                          <Paper key={floor.key} p="sm" radius="sm" className="work-structure-floor" withBorder>
                            <Stack gap="sm">
                              <Group justify="space-between" align="flex-end">
                                <NumberInput label="Número de planta" value={floor.number} min={-10} max={200}
                                  onChange={(value) => updatePortal(portalIndex, (portalValue) => updateStair(portalValue,
                                    stairIndex, (stairValue) => updateFloor(stairValue, floorIndex,
                                      (item) => ({ ...item, number: typeof value === 'number' ? value : 0 }))))} />
                                <Button type="button" size="xs" color="red" variant="subtle"
                                  onClick={() => updatePortal(portalIndex, (value) => updateStair(value, stairIndex,
                                    (item) => ({ ...item, floors: item.floors.filter((_, index) => index !== floorIndex) })))}>
                                  Quitar planta
                                </Button>
                              </Group>
                              <Group justify="space-between">
                                <Text fw={600}>Manos</Text>
                                <Button type="button" size="xs" variant="light" onClick={() => updatePortal(portalIndex,
                                  (value) => updateStair(value, stairIndex, (stairValue) => updateFloor(stairValue,
                                    floorIndex, (item) => ({
                                      ...item, hands: [...item.hands, createHand(`Mano ${String.fromCharCode(65 + item.hands.length)}`,
                                        activeTypes[0]?.id ?? '', createKey)],
                                    }))))}>Añadir mano</Button>
                              </Group>
                              {floor.hands.map((hand, handIndex) => (
                                <Paper key={hand.key} p="sm" radius="sm" withBorder>
                                  <Stack gap="sm">
                                    <Group justify="space-between" align="flex-end">
                                      <TextInput label="Nombre de la mano" value={hand.name}
                                        onChange={(event) => updatePortal(portalIndex, (value) => updateStair(value, stairIndex,
                                          (stairValue) => updateFloor(stairValue, floorIndex, (floorValue) => updateHand(
                                            floorValue, handIndex, (item) => ({ ...item, name: event.currentTarget.value })))))} />
                                      <Button type="button" size="xs" color="red" variant="subtle"
                                        onClick={() => updatePortal(portalIndex, (value) => updateStair(value, stairIndex,
                                          (stairValue) => updateFloor(stairValue, floorIndex,
                                            (item) => ({ ...item, hands: item.hands.filter((_, index) => index !== handIndex) }))))}>
                                        Quitar mano
                                      </Button>
                                    </Group>
                                    <Text size="sm" fw={600}>Composición de habitaciones</Text>
                                    {hand.rooms.map((room, roomIndex) => (
                                      <Group key={room.key} align="flex-end" grow>
                                        <Select label="Tipo de habitación" data={activeTypes
                                          .filter((type) => type.id === room.typeId
                                            || !hand.rooms.some((other, index) => index !== roomIndex && other.typeId === type.id))
                                          .map(toSelectOption)}
                                          value={room.typeId || null}
                                          onChange={(typeId) => updatePortal(portalIndex, (value) => updateStair(value, stairIndex,
                                            (stairValue) => updateFloor(stairValue, floorIndex, (floorValue) => updateHand(
                                              floorValue, handIndex, (item) => updateRoom(item, roomIndex,
                                                (current) => ({ ...current, typeId: typeId ?? '' }))))))} />
                                        <NumberInput label="Cantidad" value={room.quantity} min={1} max={20}
                                          onChange={(value) => updatePortal(portalIndex, (portalValue) => updateStair(portalValue,
                                            stairIndex, (stairValue) => updateFloor(stairValue, floorIndex, (floorValue) => updateHand(
                                              floorValue, handIndex, (item) => updateRoom(item, roomIndex,
                                                (current) => ({ ...current, quantity: typeof value === 'number' ? value : 0 }))))))} />
                                        <Button type="button" size="xs" color="red" variant="subtle"
                                          onClick={() => updatePortal(portalIndex, (value) => updateStair(value, stairIndex,
                                            (stairValue) => updateFloor(stairValue, floorIndex, (floorValue) => updateHand(
                                              floorValue, handIndex, (item) => ({
                                                ...item, rooms: item.rooms.filter((_, index) => index !== roomIndex),
                                              })))))}>
                                          Quitar tipo
                                        </Button>
                                      </Group>
                                    ))}
                                    <Button type="button" size="xs" variant="default" onClick={() => updatePortal(portalIndex,
                                      (value) => updateStair(value, stairIndex, (stairValue) => updateFloor(stairValue,
                                        floorIndex, (floorValue) => updateHand(floorValue, handIndex, (item) => ({
                                          ...item, rooms: [...item.rooms, {
                                            key: createKey(), typeId: activeTypes[0]?.id ?? '', quantity: 1,
                                          }],
                                        })))))}>Añadir tipo de habitación</Button>
                                  </Stack>
                                </Paper>
                              ))}
                            </Stack>
                          </Paper>
                        ))}
                      </Stack>
                    </Paper>
                  ))}
                </Stack>
              </Paper>
            ))
          )}

          <Paper p="md" radius="md" withBorder aria-live="polite">
            <Title order={5}>Vista previa de estructura y mediciones</Title>
            {!input ? (
              <Text c="dimmed" mt="xs">Completa todos los niveles y asigna habitaciones para calcular la previsión.</Text>
            ) : previewQuery.isPending || input !== debouncedInput ? (
              <Group mt="xs"><Loader size="sm" /><Text c="dimmed">Calculando previsión…</Text></Group>
            ) : previewQuery.isError ? (
              <TimedAlert title="No se pudo calcular la previsión">{getErrorMessage(previewQuery.error)}</TimedAlert>
            ) : previewQuery.data ? (
              <Stack gap={4} mt="xs">
                <Text>{previewQuery.data.portalCount} portales · {previewQuery.data.escaleraCount} escaleras · {previewQuery.data.plantaCount} plantas</Text>
                <Text>{previewQuery.data.manoCount} manos · {previewQuery.data.viviendaCount} viviendas · {previewQuery.data.habitacionCount} habitaciones</Text>
                {previewQuery.data.estimacionDisponible
                  ? <Text fw={600}>{previewQuery.data.puntosMedicionEstimados} puntos estimados · normativa {previewQuery.data.versionNormativaCodigo}</Text>
                  : <Text c="yellow.8">La estimación no está disponible: no hay versión normativa aplicable para {previewQuery.data.fechaNormativa}. Puedes crear la obra igualmente.</Text>}
              </Stack>
            ) : null}
          </Paper>

          <Group justify="flex-end" mt="sm" wrap="wrap">
            <Button type="button" variant="default" onClick={onClose}>Cancelar</Button>
            <Button type="submit" loading={saving} disabled={!input || input !== debouncedInput
              || previewQuery.isPending || previewQuery.isError || activeTypes.length === 0}>
              Crear obra y viviendas
            </Button>
          </Group>
        </Stack>
      </form>
    </Modal>
  )
}

const emptyValues: ObraFormValues = {
  nombre: '', cliente: '', direccion: '', fechaInicio: '', fechaLimiteEntrega: '', observaciones: '',
}

function createInitialPortal(): DraftPortal {
  return {
    key: 'portal-inicial', name: 'Portal 1', observations: '',
    stairs: [{
      key: 'escalera-inicial', name: 'Escalera 1', floors: [{
        key: 'planta-inicial', number: 1, hands: [{
          key: 'mano-inicial', name: 'A', rooms: [{ key: 'habitacion-inicial', typeId: '', quantity: 1 }],
        }],
      }],
    }],
  }
}

function createPortal(name: string, createKey: () => string, typeId: string): DraftPortal {
  return { key: createKey(), name, observations: '', stairs: [createStair('Escalera 1', createKey, typeId)] }
}

function createStair(name: string, createKey: () => string, typeId: string): DraftStair {
  return { key: createKey(), name, floors: [createFloor(0, createKey, typeId)] }
}

function createFloor(index: number, createKey: () => string, typeId: string): DraftFloor {
  return { key: createKey(), number: index + 1, hands: [createHand('A', typeId, createKey)] }
}

function createHand(name: string, typeId: string, createKey: () => string): DraftHand {
  return {
    key: createKey(), name,
    rooms: [{ key: createKey(), typeId, quantity: 1 }],
  }
}

function applyDefaultType(portals: DraftPortal[], typeId: string): DraftPortal[] {
  if (!typeId) return portals
  return portals.map((portal) => ({
    ...portal,
    stairs: portal.stairs.map((stair) => ({
      ...stair,
      floors: stair.floors.map((floor) => ({
        ...floor,
        hands: floor.hands.map((hand) => ({
          ...hand,
          rooms: hand.rooms.map((room) => room.typeId ? room : { ...room, typeId }),
        })),
      })),
    })),
  }))
}

function updateStair(portal: DraftPortal, stairIndex: number, update: (stair: DraftStair) => DraftStair): DraftPortal {
  return { ...portal, stairs: portal.stairs.map((stair, index) => index === stairIndex ? update(stair) : stair) }
}

function updateFloor(stair: DraftStair, floorIndex: number, update: (floor: DraftFloor) => DraftFloor): DraftStair {
  return { ...stair, floors: stair.floors.map((floor, index) => index === floorIndex ? update(floor) : floor) }
}

function updateHand(floor: DraftFloor, handIndex: number, update: (hand: DraftHand) => DraftHand): DraftFloor {
  return { ...floor, hands: floor.hands.map((hand, index) => index === handIndex ? update(hand) : hand) }
}

function updateRoom(hand: DraftHand, roomIndex: number, update: (room: DraftRoom) => DraftRoom): DraftHand {
  return { ...hand, rooms: hand.rooms.map((room, index) => index === roomIndex ? update(room) : room) }
}

function buildInput(values: ObraFormValues, portals: DraftPortal[]): CrearObraConEstructuraInput | null {
  if (!values.nombre.trim() || portals.length === 0) return null
  const parsedPortals: PortalEstructuraInput[] = []
  for (const portal of portals) {
    if (!portal.name.trim() || portal.stairs.length === 0) return null
    const stairs: EscaleraEstructuraInput[] = []
    for (const stair of portal.stairs) {
      if (!stair.name.trim() || stair.floors.length === 0) return null
      const floors: PlantaEstructuraInput[] = []
      for (const floor of stair.floors) {
        if (floor.hands.length === 0) return null
        const hands: ManoEstructuraInput[] = []
        for (const hand of floor.hands) {
          if (!hand.name.trim() || hand.rooms.length === 0
            || hand.rooms.some((room) => !room.typeId || room.quantity < 1)) return null
          hands.push({
            nombre: hand.name.trim(),
            habitaciones: hand.rooms.map((room) => ({ tipoHabitacionId: room.typeId, cantidad: room.quantity })),
          })
        }
        floors.push({ numero: floor.number, manos: hands })
      }
      stairs.push({ nombre: stair.name.trim(), plantas: floors })
    }
    parsedPortals.push({ nombre: portal.name.trim(), observaciones: normalizeOptional(portal.observations), escaleras: stairs })
  }
  return {
    nombre: values.nombre.trim(),
    cliente: normalizeOptional(values.cliente),
    direccion: normalizeOptional(values.direccion),
    fechaInicio: normalizeOptional(values.fechaInicio),
    fechaLimiteEntrega: normalizeOptional(values.fechaLimiteEntrega),
    observaciones: normalizeOptional(values.observaciones),
    portales: parsedPortals,
  }
}

function normalizeOptional(value: string): string | null {
  const trimmed = value.trim()
  return trimmed || null
}

function toSelectOption(type: TipoHabitacionDto) {
  return { value: type.id, label: `${type.codigo} · ${type.nombre}` }
}

function getErrorMessage(error: unknown): string {
  return error instanceof Error ? error.message : 'Se produjo un error inesperado. Inténtalo de nuevo.'
}