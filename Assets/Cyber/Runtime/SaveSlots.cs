using System;
using System.Linq;
using UnityEngine;
using static Cyber.Phrase;
using static Cyber.Portal;

namespace Cyber
{
    internal sealed partial class Shell
    {
        Saves.Slot[] slots;
        string slotParent, retrySlot;
        bool saving;
        Saves.Slot pendingSlot;
        Phrase prompt, confirmLabel;
        Action confirmed;

        Saves.Slot Latest => slots.Where(s=>s.state!=null).OrderByDescending(s=>s.written).FirstOrDefault();
        static Phrase SlotName(Saves.Slot slot) => slot.number==0?"Autosave":F("Manual {0}",slot.number);

        void Autosave()
        {
            retrySlot=null;
            try { Saves.Write(game,"auto"); retrySlot="auto"; }
            catch (Exception error) { SlotError("Autosave failed.",error); }
        }

        void Load(string id)
        {
            try
            {
                var restored=Saves.Read(data,id);
                world.Sync(restored,restore:true);
                game=restored;
                retrySlot=id;
                Open(game.RescueCheckpoint?"Result":"HUD");
            }
            catch (Exception error) { SlotError("Cannot load this save.",error); }
        }

        void SaveManual(Saves.Slot slot)
        {
            try
            {
                Saves.Write(game,slot.id);
                pendingSlot=null;
                slots=Saves.List(data);
                note=F("Saved to {0}.",SlotName(slot));
                Draw(true);
            }
            catch (Exception error) { SlotError("Save failed.",error); }
        }

        void DeleteManual(Saves.Slot slot)
        {
            try
            {
                Saves.Delete(slot);
                if (retrySlot==slot.id) retrySlot=null;
                pendingSlot=null;
                Open("Slots");
            }
            catch (Exception error) { SlotError("Could not delete this save.",error); }
        }

        void SlotError(Phrase message,Exception error)
        {
            Debug.LogWarning(error.Message);
            pendingSlot=null;
            note=message;
            Draw(true);
        }

        void BrowseSlots(bool write)
        {
            slotParent=screen;
            saving=write;
            pendingSlot=null;
            Open("Slots");
        }

        void CloseSlots()
        {
            if (pendingSlot==null || slotParent=="Create") { pendingSlot=null; Open(slotParent); return; }
            pendingSlot=null;
            Draw(true);
        }

        void Confirm(Saves.Slot slot,Phrase question,Phrase label,Action apply)
        {
            note="";
            pendingSlot=slot;
            prompt=question;
            confirmLabel=label;
            confirmed=apply;
            Draw(true);
        }

        void SlotScreen()
        {
            Frame(slotParent=="Create"?"New game":saving?"Save game":"Load game");
            if (pendingSlot!=null)
            {
                ui.Text(42,140,W-84,100,prompt,30,White,true,true);
                Preview(pendingSlot,264,false);
                ui.Button(M-316,453,300,78,"Cancel",Back,true);
                ui.Button(M+16,453,300,78,confirmLabel,confirmed);
                return;
            }
            foreach (var slot in slots) Preview(slot,110+slot.number*133,true);
            if (note.Empty) ui.Text(32,641,W-64,55,saving?"Area entry updates the autosave. Manual slots are yours.":
                "Continue opens the most recent usable save.",21,Muted,true,true);
        }

        /// <summary>Use the same identity, location and timestamp in the picker and destructive confirmations.</summary>
        void Preview(Saves.Slot slot,int y,bool actions)
        {
            var state=slot.state;
            bool latest=slot==Latest;
            ui.Panel(30,y,W-60,119,Card,latest?ui.Accent:"#29825E");
            Phrase title=latest?F("{0} · Latest",SlotName(slot)):SlotName(slot);
            ui.Text(48,y+9,215,43,title,24,latest?ui.Accent:White,true);
            if (slot.occupied)
                ui.Text(48,y+54,217,46,slot.written.ToLocalTime().ToString("yyyy-MM-dd HH:mm"),19,Muted);
            if (state==null)
                ui.Text(276,y+10,W-626,98,slot.occupied?"Unreadable or incompatible":"Empty slot",22,slot.occupied?Gold:Muted,true);
            else
            {
                var lead=state.party[0];
                ui.Portrait(271,y+19,80,kit.Portraits[lead.job]);
                float width=W-378-(actions?313:40);
                ui.Text(367,y+6,width,38,F("{0}  /  {1}  ·  Lv {2}",lead.name,lead.job,lead.level),22,White,true);
                ui.Text(367,y+44,width,32,state.success?"Sol rescued · Chapter complete":data.Areas[state.area].name,21,Mint,true);
                ui.Text(367,y+76,width,34,F("Turn {0}  /  Party {1}  /  {2} cr",state.turns,state.party.Count,state.credits),19,Muted);
            }
            if (actions) SlotActions(slot,y+23);
        }

        void SlotActions(Saves.Slot slot,int y)
        {
            if (saving)
            {
                if (slot.number==0) ui.Text(W-314,y,264,72,"Automatic",22,Muted,true,true);
                else ui.Button(W-314,y,264,72,F("Save {0}",slot.number),()=>
                {
                    if (!slot.occupied) SaveManual(slot);
                    else Confirm(slot,F("Replace {0} with this run?",SlotName(slot)),"Overwrite",()=>SaveManual(slot));
                });
                return;
            }
            Phrase load=slot.number==0?"Load autosave":F("Load {0}",slot.number);
            ui.Button(W-314,y,slot.number==0?264:128,72,load,slot.state==null?null:()=>
            {
                if (slotParent=="Pause") Confirm(slot,"Discard unsaved progress and load this save?","Load",()=>Restore(slot));
                else Restore(slot);
            });
            if (slot.number!=0) ui.Button(W-178,y,128,72,"Delete",!slot.occupied?null:()=>
                Confirm(slot,F("Permanently delete {0}?",SlotName(slot)),"Delete save",()=>DeleteManual(slot)));
        }
    }
}
