/*
 * This file is part of the Buildings and Habitats object Model (BHoM)
 * Copyright (c) 2015 - 2027, the respective contributors. All rights reserved.
 *
 * Each contributor holds copyright over their respective contributions.
 * The project versioning (Git) records all such contribution source information.
 *                                           
 *                                                                              
 * The BHoM is free software: you can redistribute it and/or modify         
 * it under the terms of the GNU Lesser General Public License as published by  
 * the Free Software Foundation, either version 3.0 of the License, or          
 * (at your option) any later version.                                          
 *                                                                              
 * The BHoM is distributed in the hope that it will be useful,              
 * but WITHOUT ANY WARRANTY; without even the implied warranty of               
 * MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the                 
 * GNU Lesser General Public License for more details.                          
 *                                                                            
 * You should have received a copy of the GNU Lesser General Public License     
 * along with this code. If not, see <https://www.gnu.org/licenses/lgpl-3.0.html>.      
 */

using BH.Engine.Versioning.Objects;
using MongoDB.Bson;
using System.ComponentModel;

namespace BH.Tests.Engine.Versioning.Helpers
{
    [Description("Fluent builder for hand-made versioning Converters used by unit-level tests (test plan §2.3 helper 4).")]
    public class ConverterBuilder
    {
        /***************************************************/
        /**** Public Methods                            ****/
        /***************************************************/

        [Description("Sets the version the converter upgrades from (Converter.PreviousVersion).")]
        public ConverterBuilder PreviousVersion(string version)
        {
            m_Converter.PreviousVersion = version;
            return this;
        }

        /***************************************************/

        [Description("Adds a type or namespace rename (Type and Namespace sections are both merged into ToNewType by the engine).")]
        public ConverterBuilder Type(string oldName, string newName)
        {
            m_Converter.ToNewType[oldName] = newName;
            return this;
        }

        /***************************************************/

        [Description("Adds a property rename. Key is FullTypeName.PropertyName, value is either FullTypeName.NewName or NewName.")]
        public ConverterBuilder Property(string oldKey, string newName)
        {
            m_Converter.ToNewProperty[oldKey] = newName;
            return this;
        }

        /***************************************************/

        [Description("Adds a method upgrade. Key is the versioning key of the old method, value is the serialised new method (or a System.Type document).")]
        public ConverterBuilder Method(string oldKey, BsonDocument newMethod)
        {
            m_Converter.ToNewMethod[oldKey] = newMethod;
            return this;
        }

        /***************************************************/

        [Description("Adds a custom (explicit) object upgrader for the given full type name.")]
        public ConverterBuilder Object(string typeName, CustomVersioningMethod upgrader)
        {
            m_Converter.ToNewObject[typeName] = upgrader;
            return this;
        }

        /***************************************************/

        [Description("Marks a type, property or method key as deleted, with the message reported to the user (MessageForDeleted).")]
        public ConverterBuilder Deleted(string key, string message)
        {
            m_Converter.MessageForDeleted[key] = message;
            return this;
        }

        /***************************************************/

        [Description("Marks a type, property or method key as not upgradable automatically, with the message reported to the user (MessageForNoUpgrade).")]
        public ConverterBuilder NoUpgrade(string key, string message)
        {
            m_Converter.MessageForNoUpgrade[key] = message;
            return this;
        }

        /***************************************************/

        [Description("Returns the converter built so far.")]
        public Converter Build()
        {
            return m_Converter;
        }

        /***************************************************/

        [Description("Lets a builder be passed where a Converter is expected, without calling Build(). A null builder gives a null converter.")]
        public static implicit operator Converter(ConverterBuilder builder)
        {
            return builder?.Build();
        }


        /***************************************************/
        /**** Private Fields                            ****/
        /***************************************************/

        private readonly Converter m_Converter = new Converter();

        /***************************************************/
    }
}

