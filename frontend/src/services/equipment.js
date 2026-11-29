import { mockEquipment } from "../data/mockEquipment";

export function getEquipment() {
  return [...mockEquipment];
}

export function getEquipmentById(id) {
  return mockEquipment.find(
    item => item.equipmentId === Number(id)
  );
}

export function createEquipment(equipment) {
  mockEquipment.push(equipment);
  return equipment;
}